namespace App.Tests;

public class EmptyFileTests
{
    private const string Header = "invoice_number,vendor,date,net,vat,total";
    private const string Empty = "The file is empty. Choose a CSV file with a header row and at least one invoice row.";
    private const string HeaderOnly = "The file has a header row but no invoice rows.";

    [Theory]
    [InlineData("", "empty", Empty)]
    [InlineData("\n\n\n", "empty", Empty)]
    [InlineData("  \r\n \r\n", "empty", Empty)]
    [InlineData(Header, "header-only", HeaderOnly)]
    [InlineData(Header + "\n\n\n", "header-only", HeaderOnly)]
    [InlineData("a,b,c", "file-error", "Missing required column(s): invoice_number, vendor, date, net, vat, total. No rows were checked.")]
    public void AC03_empty_and_header_only(string text, string status, string message)
    {
        var v = JsValidator.ValidateCsv(text);
        Assert.Equal(status, v.Status);
        Assert.Equal(message, v.Message);
        Assert.Null(v.Summary);
        Assert.Empty(v.Errors);
    }
}
