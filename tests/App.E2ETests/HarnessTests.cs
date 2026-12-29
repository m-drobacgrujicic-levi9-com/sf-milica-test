using Microsoft.Playwright;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class HarnessTests
{
    private readonly E2EFixture _fixture;

    public HarnessTests(E2EFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task AC01_missing_chromium_names_install_command()
    {
        const string variable = "PLAYWRIGHT_BROWSERS_PATH";
        var previous = Environment.GetEnvironmentVariable(variable);
        var empty = Directory.CreateTempSubdirectory("no-browsers").FullName;
        try
        {
            Environment.SetEnvironmentVariable(variable, empty);
            using var playwright = await Playwright.CreateAsync();
            var e = await Assert.ThrowsAsync<InvalidOperationException>(() => E2EFixture.LaunchChromiumAsync(playwright));
            Assert.Contains("playwright.ps1 install chromium", e.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, previous);
            Directory.Delete(empty, recursive: true);
        }
    }

    [Fact]
    public async Task AC13_request_to_other_host_fails()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        var port = new Uri(_fixture.Server.BaseUrl).Port;
        var url = $"http://localhost:{port}/index.html";
        var e = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            session.RunAsync(page => page.GotoAsync(url), "AC13_probe_other_host"));
        Assert.Contains(url, e.Message);
        Directory.Delete(PageSession.EvidenceFolder("AC13_probe_other_host"), recursive: true);
    }

    [Fact]
    public async Task AC14_failure_leaves_screenshot_and_trace()
    {
        const string failing = "AC14_probe_failing";
        const string passing = "AC14_probe_passing";

        await using (var failed = await PageSession.StartAsync(_fixture))
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => failed.RunAsync(async _ =>
            {
                await failed.GotoStartAsync();
                throw new InvalidOperationException("probe failure");
            }, failing));
        }
        var folder = PageSession.EvidenceFolder(failing);
        try
        {
            Assert.True(File.Exists(Path.Combine(folder, "screenshot.png")));
            Assert.True(File.Exists(Path.Combine(folder, "trace.zip")));
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }

        await using var ok = await PageSession.StartAsync(_fixture);
        await ok.RunAsync(_ => ok.GotoStartAsync(), passing);
        Assert.False(Directory.Exists(PageSession.EvidenceFolder(passing)));
    }
}
