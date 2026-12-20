namespace AngleSharp.Wasm.Tests;

using AngleSharp.Dom;
using AngleSharp.Wasm.Dom;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

/// <summary>
/// The objects of WebAssembly belong to their document: a document that is gone takes its
/// instances, memories and functions along, and a new document starts with none of them.
/// </summary>
[TestFixture]
public sealed class WasmLifetimeTests
{
    // (module
    //   (import "env" "f" (func $f (param i32) (result i32)))
    //   (memory (export "memory") 1)
    //   (func (export "call") (param i32) (result i32) local.get 0 call $f))
    private const string Program = """
        (module
          (import "env" "f" (func $f (param i32) (result i32)))
          (memory (export "memory") 1)
          (func (export "call") (param i32) (result i32) local.get 0 call $f))
        """;

    [Test]
    public void DocumentWithoutWebAssemblyIsCollected()
    {
        var document = Forget(useWasm: false, dispose: true);

        Assert.That(IsCollected(document), Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void DocumentWithAnInstanceImportingAFunctionIsCollected(bool dispose)
    {
        IsCollected(new WeakReference(null));
        var memories = LiveMemories();
        var document = Forget(useWasm: true, dispose);

        Assert.That(IsCollected(document), Is.True);
        // the store went with it: Wasmtime released its memory (a pinned array)
        Assert.That(LiveMemories(), Is.LessThanOrEqualTo(memories));
    }

    private static int LiveMemories()
    {
        var field = typeof(WasmJsMemory).Assembly.GetType("AngleSharp.Wasm.HostMemory")!
            .GetField("Memories", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var memories = (System.Collections.ICollection)field.GetValue(null)!;

        lock (memories)
        {
            return memories.Count;
        }
    }

    [Test]
    public void NewDocumentDoesNotShareTheObjectsOfThePrevious()
    {
        using var context = BrowsingContext.New(Configuration.Default.WithWasm());
        var first = context.OpenNewAsync().GetAwaiter().GetResult();
        var firstRealm = Realm(first);
        var second = context.OpenNewAsync().GetAwaiter().GetResult();

        Assert.That(Realm(second), Is.Not.SameAs(firstRealm));
        Assert.That(Realm(first), Is.SameAs(firstRealm));
    }

    private static object Realm(IDocument document) =>
        typeof(WebAssembly).GetMethod("GetRealm", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, new object[] { document.DefaultView! })!;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Forget(bool useWasm, bool dispose)
    {
        var context = BrowsingContext.New(Configuration.Default.WithWasm());
        var document = context.OpenNewAsync().GetAwaiter().GetResult();

        if (useWasm)
        {
            var window = document.DefaultView!;
            var bytes = Wasmtime.Module.ConvertText(Program);
            // like a function of a script, the import holds on to its document
            WasmJsCallable f = arguments => (document.Title?.Length ?? 0) * 0 + Convert.ToInt32(arguments[0]);
            var imports = new Dictionary<string, IDictionary<string, WasmJsImportValue>>
            {
                ["env"] = new Dictionary<string, WasmJsImportValue> { ["f"] = f },
            };
            var source = WebAssembly.InstantiateAsync(window, bytes, imports).GetAwaiter().GetResult();
            var call = (WasmJsCallable)source.Instance.ScriptExports["call"]!;
            Assert.That(call(new object?[] { 2.0 }), Is.EqualTo(2));
            _ = ((WasmJsMemory)source.Instance.ScriptExports["memory"]!).ScriptBuffer;
        }

        if (dispose)
        {
            context.Dispose();
        }

        return new WeakReference(document);
    }

    private static bool IsCollected(WeakReference reference)
    {
        // a few rounds, as finalizers (e.g. of the store) release more
        for (var i = 0; i < 10; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        return !reference.IsAlive;
    }
}
