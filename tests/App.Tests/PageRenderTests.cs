namespace App.Tests;

// Render tests of today's page, run through the harness (A-10).
public class PageRenderTests
{
    private const string Header = "invoice_number,vendor,date,net,vat,total\n";
    private static readonly string SamplePath = RepoPaths.File("samples", "sample-invoices.csv");

    [Fact]
    public void AC04_drag_over_leave_drop()
    {
        var page = new PageHarness();
        var text = File.ReadAllText(SamplePath);

        page.DragOver();
        Assert.True(page.LastPreventDefault);
        Assert.True(page.DropAreaHasClass("over"));

        page.DragLeave();
        Assert.False(page.DropAreaHasClass("over"));

        page.DragOver();
        page.Drop("sample-invoices.csv", text.Length, text);
        Assert.False(page.DropAreaHasClass("over"));
        Assert.Equal(1, page.PendingReads);

        page.FinishRead(0, text);
        Assert.NotEmpty(page.Result().ByTag("table"));
    }

    [Fact]
    public void AC04_drop_without_file_changes_nothing()
    {
        var page = new PageHarness();
        var before = page.Result();

        page.DragOver();
        page.DropNothing();

        Assert.Equal(0, page.PendingReads);
        Assert.False(page.DropAreaHasClass("over"));
        var after = page.Result();
        Assert.Equal(before.AllText(), after.AllText());
        Assert.Equal(before.Children.Count, after.Children.Count);
    }

    [Fact]
    public void AC06_late_reader_is_ignored()
    {
        var page = new PageHarness();
        var a = Header + "A-1,Acme,2024-01-15,100.00,21.00,121.00\n";
        var b = Header + "B-1,Acme,2024-01-15,100.00,21.00,999.00\n";
        page.Choose("a.csv", a.Length, a);
        page.Choose("b.csv", b.Length, b);
        Assert.Equal(2, page.PendingReads);

        page.FinishRead(1, b);
        var afterB = page.Result();
        Assert.Contains(afterB.ByTag("td"), td => td.Text == "B-1");

        page.FinishRead(0, a);
        var result = page.Result();
        Assert.DoesNotContain(result.ByTag("td"), td => td.Text == "A-1");
        Assert.Contains(result.ByTag("td"), td => td.Text == "B-1");
        Assert.Equal(afterB.AllText(), result.AllText());
    }

    [Fact]
    public void THR01_vendor_html_stays_text()
    {
        const string vendor = "<img src=x onerror=alert(1)>";
        var csv = Header + $"\"{vendor}\",\"{vendor}\",,100.00,21.00,121.00\n";
        var page = new PageHarness();
        page.Choose("v.csv", csv.Length, csv);
        page.FinishRead(0, csv);

        var result = page.Result();
        Assert.Empty(result.ByTag("img"));
        // Today's table does not show the vendor column; the invoice number column carries the same hostile
        // string so that a td holds it (the vendor itself is checked by the scan of AC-11 once rendered).
        Assert.Contains(result.ByTag("td"), td => td.Text == vendor);
    }

    private static void AssertError(Node result, string message)
    {
        var box = Assert.Single(result.ByClass("message-error"));
        var svg = Assert.Single(box.ByTag("svg"));
        Assert.Equal("true", svg.Attrs["aria-hidden"]);
        Assert.Equal(message, box.Text);
        Assert.Empty(result.ByTag("table"));
    }

    private static void AssertBanner(Node result, string message)
    {
        var box = Assert.Single(result.ByClass("banner-success"));
        Assert.Equal("true", Assert.Single(box.ByTag("svg")).Attrs["aria-hidden"]);
        Assert.Equal(message, box.Text);
        Assert.Empty(result.ByTag("table"));
        Assert.Empty(result.ByClass("message-error"));
    }

    private const string ThreeValid = Header
        + "A-1,Acme,2024-01-15,100.00,21.00,121.00\n"
        + "A-2,Acme,2024-01-16,100.00,21.00,121.00\n"
        + "A-3,Acme,2024-01-17,100.00,21.00,121.00\n";

    public static IEnumerable<object[]> StateRows() => new[]
    {
        new object[] { "checking", "ok.csv", 10L, Header },
        new object[] { "wrong type", "notes.txt", 10L, "x" },
        new object[] { "too large", "big.csv", 10485761L, "x" },
        new object[] { "empty", "empty.csv", 0L, "" },
        new object[] { "missing column", "m.csv", 40L, "invoice_number,vendor,date,net,total\n" },
        new object[] { "unreadable", "r.csv", 10L, "x" },
        new object[] { "valid", "v.csv", 300L, ThreeValid },
    };

    [Theory]
    [MemberData(nameof(StateRows))]
    public void AC06_states(string state, string name, long size, string content)
    {
        var page = new PageHarness();
        page.Choose(name, size, content);
        switch (state)
        {
            case "checking":
                var result = page.Result();
                var spinner = Assert.Single(result.ByClass("spinner"));
                Assert.Equal("true", spinner.Attrs["aria-hidden"]);
                Assert.Equal("Checking file…", Assert.Single(result.ByTag("p")).Text);
                break;
            case "wrong type":
                AssertError(page.Result(), "Only .csv files can be checked.");
                break;
            case "too large":
                AssertError(page.Result(), "The file is larger than 10 MB and was not checked.");
                break;
            case "empty":
                page.FinishRead(0, content);
                AssertError(page.Result(), page.Result().Text);
                Assert.NotEqual("", page.Result().Text);
                break;
            case "missing column":
                page.FinishRead(0, content);
                AssertError(page.Result(), "Missing required column(s): vat. No rows were checked.");
                break;
            case "unreadable":
                page.FailRead(0);
                AssertError(page.Result(), "The file could not be read.");
                break;
            default:
                page.FinishRead(0, content);
                AssertBanner(page.Result(), "All 3 rows are valid.");
                break;
        }
    }

    [Fact]
    public void AC06_second_file_replaces_first()
    {
        var page = new PageHarness();
        var sample = File.ReadAllText(SamplePath);
        page.Choose("sample-invoices.csv", sample.Length, sample);
        page.FinishRead(0, sample);
        Assert.NotEmpty(page.Result().ByTag("table"));

        page.Choose("v.csv", ThreeValid.Length, ThreeValid);
        page.FinishRead(1, ThreeValid);
        var result = page.Result();
        AssertBanner(result, "All 3 rows are valid.");
        Assert.DoesNotContain("Total rows: 14", result.Text);
    }

    [Fact]
    public void AC06_aria_live_kept()
    {
        var html = File.ReadAllText(RepoPaths.File("index.html"));
        Assert.Matches(@"<div id=""result""[^>]*aria-live=""polite""", html);
    }
}
