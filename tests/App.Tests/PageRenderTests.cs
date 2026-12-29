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
}
