namespace AngleSharp.Wasm.Tests;

using AngleSharp.Scripting;
using AngleSharp.Dom;
using AngleSharp.Io;
using AngleSharp.Js;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// Runs the output of real toolchains (Fixtures/*, rebuilt by their build.sh) in pages with
/// scripts, as a browser would: the glue code of the toolchain fetches the module, instantiates
/// it with its import object and talks to it through the exports and memory.buffer.
/// Each page writes what it found as JSON to #result and sets data-state to done or error.
/// </summary>
[TestFixture]
public sealed class ToolchainTests
{
    private const string Report = @"
<script>
  function report(state, data) {
    document.getElementById('result').textContent = typeof data === 'string' ? data : JSON.stringify(data);
    document.body.setAttribute('data-state', state);
  }
  function fail(e) {
    report('error', String(e) + '\n' + (e && e.stack || ''));
  }
  window.addEventListener('error', e => fail(e.error || e.message));
  window.addEventListener('unhandledrejection', e => fail(e.reason));
</script>";

    [TestCase(Surface.Reflection)]
    [TestCase(Surface.Generated)]
    public async Task TinyGoProgramRunsWithItsWasmExec(Surface surface)
    {
        var page = await RunAsync(surface, @"<!doctype html><body><div id=output></div><pre id=result></pre>" + Report + @"
<script src=/tinygo/wasm_exec.js></script>
<script>
  let ready = null;
  window.onGoReady = value => { ready = value; };
  const go = new Go();
  WebAssembly.instantiateStreaming(fetch('/tinygo/main.wasm'), go.importObject).then(result => {
    go.run(result.instance);
    report('done', {
      output: document.getElementById('output').textContent,
      ready: ready,
      shout: goShout('hello wasm'),
      sum: goSum([1, 2, 3, 4, 5]),
    });
  }).catch(fail);
</script>");

        Assert.That(page.Result.GetProperty("output").GetString(), Is.EqualTo("Hello from TinyGo"), page.Log);
        Assert.That(page.Result.GetProperty("ready").GetString(), Is.EqualTo("ready"), page.Log);
        Assert.That(page.Result.GetProperty("shout").GetString(), Is.EqualTo("HELLO WASM!"), page.Log);
        Assert.That(page.Result.GetProperty("sum").GetInt32(), Is.EqualTo(15), page.Log);
    }

    [TestCase(Surface.Reflection)]
    [TestCase(Surface.Generated)]
    public async Task WasmBindgenModuleRunsWithItsGlue(Surface surface)
    {
        var page = await RunAsync(surface, @"<!doctype html><body><div id=output></div><pre id=result></pre>" + Report + @"
<script type=module>
  import init, { greet, sum, call_twice, Counter } from '/wasm-bindgen/fixture.js';
  try {
    await init();
    const counter = new Counter('clicks');
    counter.increment();
    counter.increment();
    const described = counter.describe();
    counter.free();
    report('done', {
      output: document.getElementById('output').textContent,
      greet: greet('AngleSharp äöü'),
      sum: String(sum(new Int32Array([1, 2, 3, 2147483647]))),
      sumType: typeof sum(new Int32Array([1])),
      callTwice: call_twice(x => x * 3, 2),
      callTwiceObject: call_twice(x => ({ n: (x.n || 1) + 1 }), {}).n,
      counter: described,
    });
  } catch (e) {
    fail(e);
  }
</script>");

        Assert.That(page.Result.GetProperty("output").GetString(), Is.EqualTo("Hello from Rust"), page.Log);
        Assert.That(page.Result.GetProperty("greet").GetString(), Is.EqualTo("Hello, AngleSharp äöü!"), page.Log);
        Assert.That(page.Result.GetProperty("sum").GetString(), Is.EqualTo("2147483653"), page.Log);
        Assert.That(page.Result.GetProperty("sumType").GetString(), Is.EqualTo("bigint"), page.Log);
        Assert.That(page.Result.GetProperty("callTwice").GetInt32(), Is.EqualTo(18), page.Log);
        Assert.That(page.Result.GetProperty("callTwiceObject").GetInt32(), Is.EqualTo(3), page.Log);
        Assert.That(page.Result.GetProperty("counter").GetString(), Is.EqualTo("clicks: 2"), page.Log);
    }

    [TestCase(Surface.Reflection)]
    [TestCase(Surface.Generated)]
    public async Task EmscriptenProgramRunsWithItsGlue(Surface surface)
    {
        var page = await RunAsync(surface, @"<!doctype html><body><div id=output></div><pre id=result></pre>" + Report + @"
<script src=/emscripten/main.js></script>
<script>
  const printed = [];
  createModule({ print: text => printed.push(text) }).then(module => {
    const shout = module.cwrap('shout', 'string', ['string']);
    const before = module.HEAPU8.length;
    const before_shout = shout('before');
    const sum = module.ccall('grow_and_sum', 'number', ['number'], [8]);
    report('done', {
      printed: printed,
      output: document.getElementById('output').textContent,
      add: module.ccall('add', 'number', ['number', 'number'], [2, 40]),
      beforeShout: before_shout,
      sum: sum,
      grown: module.HEAPU8.length > before,
      afterShout: shout('after growth'),
    });
  }).catch(fail);
</script>");

        Assert.That(page.Result.GetProperty("printed").EnumerateArray().Select(e => e.GetString()), Is.EqualTo(new[] { "Hello from Emscripten" }), page.Log);
        Assert.That(page.Result.GetProperty("output").GetString(), Is.EqualTo("Hello from C"), page.Log);
        Assert.That(page.Result.GetProperty("add").GetInt32(), Is.EqualTo(42), page.Log);
        Assert.That(page.Result.GetProperty("beforeShout").GetString(), Is.EqualTo("BEFORE!"), page.Log);
        // 2048 pages of 4 KiB, each holding its number modulo 256: 8 times 0 + ... + 255
        Assert.That(page.Result.GetProperty("sum").GetInt32(), Is.EqualTo(8 * 32640), page.Log);
        Assert.That(page.Result.GetProperty("grown").GetBoolean(), Is.True, page.Log);
        Assert.That(page.Result.GetProperty("afterShout").GetString(), Is.EqualTo("AFTER GROWTH!"), page.Log);
    }

    // AngleSharp.Js 1.3.0 gives a worker none of the services of its page (so neither the
    // runtime factory of WithWasm nor, for reflection, the library reach it), never calls a bare
    // onmessage and clones a Uint8Array as an ArrayBuffer; all of them are fixed for its next
    // release, against which this test passes.
    [Ignore("Needs AngleSharp.Js 1.3.1, whose workers have the services of their page.")]
    [TestCase(Surface.Reflection)]
    [TestCase(Surface.Generated)]
    public async Task WebAssemblyRunsInAWorker(Surface surface)
    {
        var page = await RunAsync(surface, @"<!doctype html><body><pre id=result></pre>" + Report + @"
<script>
  // (module (func (export ""answer"") (result i32) i32.const 42))
  const bytes = [0, 97, 115, 109, 1, 0, 0, 0, 1, 5, 1, 96, 0, 1, 127, 3, 2, 1, 0,
    7, 10, 1, 6, 97, 110, 115, 119, 101, 114, 0, 0, 10, 6, 1, 4, 0, 65, 42, 11];
  const worker = new Worker('/worker.js');
  worker.onmessage = e => report(e.data.error ? 'error' : 'done', e.data);
  worker.onerror = e => fail(e.message || e);
  worker.postMessage(new Uint8Array(bytes));
</script>", new Dictionary<string, string>
        {
            ["/worker.js"] = @"
onmessage = async e => {
  try {
    const { instance } = await WebAssembly.instantiate(e.data);
    postMessage({ answer: instance.exports.answer(), kind: Object.prototype.toString.call(e.data) });
  } catch (error) {
    postMessage({ error: String(error) + '\n' + (error && error.stack || '') });
  }
};",
        });

        Assert.That(page.Result.GetProperty("answer").GetInt32(), Is.EqualTo(42), page.Log);
        Assert.That(page.Result.GetProperty("kind").GetString(), Is.EqualTo("[object Uint8Array]"), page.Log);
    }

    /// <summary>
    /// How the script engine finds the DOM of AngleSharp.Wasm and AngleSharp.Io (fetch).
    /// </summary>
    public enum Surface
    {
        /// <summary>By reflecting over the libraries of the services (the default).</summary>
        Reflection,

        /// <summary>By the registrations generated at build time (trimmed or AoT apps).</summary>
        Generated,
    }

    private static async Task<PageRun> RunAsync(Surface surface, string html, IDictionary<string, string>? files = null)
    {
        var console = new RecordingConsole();
        var pages = new Dictionary<string, string>(files ?? new Dictionary<string, string>()) { ["/index.html"] = html };
        var requester = new FixtureRequester(pages);
        var config = Configuration.Default
            .WithWasm()
            .WithNavigator()
            .WithEventLoop()
            .WithConsoleLogger(_ => console)
            .With(requester)
            .WithDefaultLoader(new LoaderOptions { IsResourceLoadingEnabled = true });
        config = surface == Surface.Generated
            ? config.WithJs(DomRegistrations.Combine(WasmDom.Register, IoDom.Register))
            : config.WithJs();
        var context = BrowsingContext.New(config);
        var document = await context.OpenAsync(FixtureRequester.Origin + "/index.html");
        await document.WhenStable();
        var watch = Stopwatch.StartNew();
        string? state;

        while ((state = document.Body?.GetAttribute("data-state")) is null && watch.Elapsed < TimeSpan.FromSeconds(30))
        {
            await Task.Delay(20);
        }

        var result = document.GetElementById("result")?.TextContent ?? string.Empty;
        var log = $"state: {state ?? "(none)"}\nresult: {result}\nrequested: {string.Join(", ", requester.Paths)}\nconsole:\n{string.Join("\n", console.Lines)}";

        // the glue of Emscripten and wasm-bindgen falls back to instantiate(bytes) quietly when
        // instantiateStreaming fails, which would hide a broken streaming path
        if (state != "done" || console.Lines.Any(line => line.Contains("falling back", StringComparison.OrdinalIgnoreCase)))
        {
            Assert.Fail(log);
        }

        return new PageRun(JsonDocument.Parse(result).RootElement, log);
    }

    private sealed record PageRun(JsonElement Result, string Log);

    private sealed class RecordingConsole : IConsoleLogger
    {
        public List<string> Lines { get; } = new();

        public void Log(object[] values)
        {
            lock (Lines)
            {
                Lines.Add(string.Join(" ", values.Select(v => v?.ToString())));
            }
        }
    }
}
