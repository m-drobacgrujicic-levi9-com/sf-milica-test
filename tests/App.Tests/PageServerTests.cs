using System.Net.Sockets;
using System.Text;
using App.E2ETests;

namespace App.Tests;

public class PageServerTests : IDisposable
{
    private readonly PageServer _server = new(RepoPaths.Root);

    public void Dispose() => _server.Dispose();

    [Theory]
    [InlineData("/index.html", "index.html", "text/html")]
    [InlineData("/src/page.js", "src/page.js", "text/javascript")]
    [InlineData("/samples/sample-invoices.csv", "samples/sample-invoices.csv", "text/csv")]
    public async Task AC15_serves_the_file_bytes_with_its_content_type(string url, string file, string type)
    {
        using var http = new HttpClient();
        var response = await http.GetAsync(_server.BaseUrl.TrimEnd('/') + url);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(type, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(File.ReadAllBytes(RepoPaths.File(file.Split('/'))), await response.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("/../App.sln")]
    [InlineData("/%2e%2e/App.sln")]
    [InlineData("/%2E%2E%2FApp.sln")]
    [InlineData("/src/..%5C..%5CApp.sln")]
    [InlineData("/.git/config")]
    [InlineData("/missing.js")]
    [InlineData("/App.sln")]
    [InlineData("/src/")]
    public async Task AC15_THR01_answers_404_for_traversal_hidden_and_missing_files(string target)
    {
        Assert.Equal(404, await RawStatus("GET", target));
    }

    [Fact]
    public async Task AC15_post_answers_405()
    {
        Assert.Equal(405, await RawStatus("POST", "/index.html"));
    }

    [Fact]
    public void AC15_listens_on_127_0_0_1_only()
    {
        Assert.Equal("127.0.0.1", _server.Address.ToString());
        Assert.StartsWith("http://127.0.0.1:", _server.BaseUrl);
    }

    // Raw HTTP: HttpClient and Uri would normalise the traversal targets before sending.
    private async Task<int> RawStatus(string method, string target)
    {
        var uri = new Uri(_server.BaseUrl);
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(uri.Host, uri.Port);
        var stream = tcp.GetStream();
        var request = $"{method} {target} HTTP/1.1\r\nHost: {uri.Authority}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(request));
        using var reader = new StreamReader(stream, Encoding.ASCII);
        var statusLine = await reader.ReadLineAsync();
        return int.Parse(statusLine!.Split(' ')[1]);
    }
}
