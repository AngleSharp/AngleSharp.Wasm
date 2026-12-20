namespace AngleSharp.Wasm.Tests;

using AngleSharp.Io;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Serves the files of the Fixtures folder (the output of real toolchains) and pages given
/// in memory under https://fixtures.test/, with the content types a web server would give
/// them (application/wasm for modules, so the streaming APIs take them).
/// </summary>
internal sealed class FixtureRequester : BaseRequester
{
    public const string Origin = "https://fixtures.test";

    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "Fixtures");

    private readonly IReadOnlyDictionary<string, string> _pages;

    public FixtureRequester(IReadOnlyDictionary<string, string>? pages = null)
    {
        _pages = pages ?? new Dictionary<string, string>();
    }

    public List<string> Paths { get; } = new();

    public override bool SupportsProtocol(string protocol) =>
        string.Equals(protocol, "https", StringComparison.OrdinalIgnoreCase);

    protected override Task<IResponse?> PerformRequestAsync(Request request, CancellationToken cancel)
    {
        var path = request.Address.PathName;
        var response = new DefaultResponse { Address = request.Address };
        lock (Paths)
        {
            Paths.Add(path);
        }

        if (_pages.TryGetValue(path, out var page))
        {
            Respond(response, Encoding.UTF8.GetBytes(page), path);
        }
        else if (!string.Equals(request.Address.HostName, "fixtures.test", StringComparison.OrdinalIgnoreCase) || path.Contains(".."))
        {
            response.StatusCode = HttpStatusCode.NotFound;
            response.Content = new MemoryStream();
        }
        else
        {
            var file = Path.Combine(Root, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            if (File.Exists(file))
            {
                Respond(response, File.ReadAllBytes(file), path);
            }
            else
            {
                response.StatusCode = HttpStatusCode.NotFound;
                response.Content = new MemoryStream();
            }
        }

        return Task.FromResult<IResponse?>(response);
    }

    private static void Respond(DefaultResponse response, byte[] content, string path)
    {
        response.StatusCode = HttpStatusCode.OK;
        response.Headers["Content-Type"] = Path.GetExtension(path) switch
        {
            ".wasm" => "application/wasm",
            ".js" or ".mjs" => "text/javascript",
            _ => "text/html; charset=utf-8",
        };
        response.Content = new MemoryStream(content);
    }
}
