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
        AssertTiles(page.Result(), "14", "6", "8");
    }

    private static void AssertTiles(Node result, string total, string valid, string errors)
    {
        var tiles = Assert.Single(result.ByClass("tiles"));
        Assert.Equal(new[] { "tile tile-total", "tile tile-valid", "tile tile-errors" },
            tiles.Children.Select(t => t.ClassName));
        Assert.Equal(new[] { "Total rows", "Valid rows", "Rows with errors" },
            tiles.Children.Select(t => Assert.Single(t.ByClass("tile-label")).Text));
        Assert.Equal(new[] { total, valid, errors },
            tiles.Children.Select(t => Assert.Single(t.ByClass("tile-value")).Text));
        Assert.Empty(result.ByTag("ul"));
        Assert.Empty(result.ByClass("summary"));
    }

    private static void AssertChips(Node result, params string[] counts)
    {
        var chips = Assert.Single(result.ByClass("rule-chips")).Children;
        Assert.All(chips, c => Assert.Equal("rule-chip", c.ClassName));
        Assert.Equal(JsValidator.Rules(), chips.Select(c => Assert.Single(c.ByClass("rule-chip-name")).Text));
        Assert.Equal(counts, chips.Select(c => Assert.Single(c.ByClass("rule-chip-count")).Text));
    }

    [Fact]
    public void AC07_tiles_and_chips_for_sample()
    {
        var page = new PageHarness();
        var text = File.ReadAllText(SamplePath);
        page.Choose("sample-invoices.csv", text.Length, text);
        page.FinishRead(0, text);
        AssertTiles(page.Result(), "14", "6", "8");
        AssertChips(page.Result(), "3", "2", "3", "1", "1");
    }

    [Fact]
    public void AC07_zero_chips_for_valid_file()
    {
        var page = new PageHarness();
        page.Choose("v.csv", ThreeValid.Length, ThreeValid);
        page.FinishRead(0, ThreeValid);
        AssertTiles(page.Result(), "3", "3", "0");
        AssertChips(page.Result(), "0", "0", "0", "0", "0");
    }

    [Fact]
    public void AC09_error_table_for_sample()
    {
        var page = new PageHarness();
        var text = File.ReadAllText(SamplePath);
        page.Choose("sample-invoices.csv", text.Length, text);
        page.FinishRead(0, text);

        var wrap = Assert.Single(page.Result().ByClass("table-wrap"));
        var table = Assert.Single(wrap.ByTag("table"));
        var heads = table.ByTag("th").ToList();
        Assert.Equal(new[] { "Row", "Invoice number", "Rule", "Message" }, heads.Select(h => h.Text));
        Assert.All(heads, h => Assert.Equal("col", h.Attrs["scope"]));

        var expected = JsValidator.ValidateCsv(text).Errors;
        var rows = Assert.Single(table.ByTag("tbody")).Children;
        Assert.Equal(10, rows.Count);
        Assert.Equal((5, 14), (expected.First().Row, expected.Last().Row));
        for (var i = 0; i < rows.Count; i++)
        {
            var cells = rows[i].Children;
            Assert.Equal(expected[i].Row.ToString(), cells[0].Text);
            Assert.Equal(expected[i].InvoiceNumber, cells[1].Text);
            Assert.Equal(expected[i].Message, cells[3].Text);
            var badge = Assert.Single(cells[2].ByClass("rule-badge"));
            Assert.Equal("span", badge.Tag);
            Assert.Equal(expected[i].Rule, badge.Text);
            Assert.Empty(cells[2].ByTag("svg"));
        }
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
                AssertTiles(page.Result(), "3", "3", "0");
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
        AssertTiles(result, "3", "3", "0");
    }

    [Fact]
    public void AC06_aria_live_kept()
    {
        var html = File.ReadAllText(RepoPaths.File("index.html"));
        Assert.Matches(@"<div id=""result""[^>]*aria-live=""polite""", html);
    }
}
