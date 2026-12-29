using System.Net;

namespace App.E2ETests;

/// <summary>
/// Serves index.html, src/** and samples/** of the repository on 127.0.0.1 for the e2e tests.
/// Everything else answers 404; only GET and HEAD are allowed (THR-01).
/// </summary>
public sealed class PageServer : IDisposable, IAsyncDisposable
{
    private readonly string _root;
    private readonly HttpListener _listener = new();
    private readonly Task _loop;

    public string BaseUrl { get; }
    public IPAddress Address { get; } = IPAddress.Loopback;

    public PageServer(string root)
    {
        _root = Path.GetFullPath(root);
        BaseUrl = StartOnFreePort();
        _loop = Task.Run(Serve);
    }

    private string StartOnFreePort()
    {
        for (var attempt = 0; ; attempt++)
        {
            var port = FreePort();
            var prefix = $"http://127.0.0.1:{port}/";
            _listener.Prefixes.Clear();
            _listener.Prefixes.Add(prefix);
            try
            {
                _listener.Start();
                return prefix;
            }
            catch (HttpListenerException) when (attempt < 20)
            {
                // the port was taken between the probe and the start: try another one
            }
        }
    }

    private static int FreePort()
    {
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        try { return ((IPEndPoint)probe.LocalEndpoint).Port; }
        finally { probe.Stop(); }
    }

    private async Task Serve()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try { context = await _listener.GetContextAsync(); }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException) { return; }
            Handle(context);
        }
    }

    private void Handle(HttpListenerContext context)
    {
        var response = context.Response;
        try
        {
            var method = context.Request.HttpMethod;
            if (method != "GET" && method != "HEAD")
            {
                response.StatusCode = 405;
                response.AddHeader("Allow", "GET, HEAD");
                return;
            }
            var file = Resolve(context.Request.RawUrl ?? "");
            if (file == null)
            {
                response.StatusCode = 404;
                return;
            }
            var bytes = File.ReadAllBytes(file);
            response.StatusCode = 200;
            response.ContentType = ContentTypeOf(file);
            response.ContentLength64 = bytes.Length;
            if (method == "GET") response.OutputStream.Write(bytes, 0, bytes.Length);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            response.StatusCode = 404;
        }
        finally
        {
            response.Close();
        }
    }

    // Judges the raw request target; returns the file to serve, or null for a 404.
    private string? Resolve(string rawTarget)
    {
        var query = rawTarget.IndexOf('?');
        var path = Uri.UnescapeDataString(query < 0 ? rawTarget : rawTarget[..query]);
        if (!path.StartsWith('/') || path.Contains('\\') || path.Contains('\0')) return null;

        var segments = path[1..].Split('/');
        if (segments.Any(s => s.Length == 0 || s.StartsWith('.'))) return null;
        var allowed = segments.Length == 1 ? segments[0] == "index.html" : segments[0] is "src" or "samples";
        if (!allowed) return null;

        var full = Path.GetFullPath(Path.Combine(_root, string.Join('/', segments)));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return null;
        return File.Exists(full) ? full : null;
    }

    private static string ContentTypeOf(string file) => Path.GetExtension(file) switch
    {
        ".html" => "text/html",
        ".js" => "text/javascript",
        ".css" => "text/css",
        ".csv" => "text/csv",
        _ => "application/octet-stream",
    };

    public void Dispose()
    {
        _listener.Close();
        _loop.Wait();
    }

    public async ValueTask DisposeAsync()
    {
        _listener.Close();
        await _loop;
    }
}
