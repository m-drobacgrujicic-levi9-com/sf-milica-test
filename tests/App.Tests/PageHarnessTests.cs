namespace App.Tests;

// Smoke tests of the render harness itself (AC-04 depends on it).
public class PageHarnessTests
{
    private static readonly string SamplePath = RepoPaths.File("samples", "sample-invoices.csv");

    [Fact]
    public void Harness_loads_page_and_shows_checking_text()
    {
        var page = new PageHarness();
        var text = File.ReadAllText(SamplePath);
        page.Choose("sample-invoices.csv", text.Length, text);
        Assert.Equal(1, page.PendingReads);
        Assert.Contains("Checking file…", page.Result().AllText());
    }

    [Fact]
    public void Harness_finish_read_renders_a_result()
    {
        var page = new PageHarness();
        var text = File.ReadAllText(SamplePath);
        page.Choose("sample-invoices.csv", text.Length, text);
        page.FinishRead(0, text);
        Assert.NotEmpty(page.Result().Children);
        Assert.NotEmpty(page.Result().ByTag("table"));
    }
}
