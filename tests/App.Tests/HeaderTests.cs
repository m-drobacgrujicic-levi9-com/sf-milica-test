namespace App.Tests;

public class HeaderTests
{
    private const string Missing = ". No rows were checked.";

    [Theory]
    [InlineData("invoice_number,vendor,date,net,vat,total")]
    [InlineData("total,vat,net,date,vendor,invoice_number,notes")]
    [InlineData(" Invoice_Number , VENDOR ,date,net,vat,total")]
    [InlineData("invoice_number,vendor,date,net,vat,total,vendor")]
    public void AC02_rows_are_checked(string header)
    {
        var v = JsValidator.ValidateCsv(header + "\nx,x,x,x,x,x");
        Assert.Equal("checked", v.Status);
        Assert.Equal(1, v.Summary!.TotalRows);
    }

    [Theory]
    [InlineData("invoice_number,vendor,date,net,total", "vat")]
    [InlineData("invoice_number,vendor,date,net", "vat, total")]
    [InlineData("a,b,c", "invoice_number, vendor, date, net, vat, total")]
    public void AC02_missing_columns_are_one_file_error(string header, string names)
    {
        var v = JsValidator.ValidateCsv(header + "\n1,2,3");
        Assert.Equal("file-error", v.Status);
        Assert.Equal("Missing required column(s): " + names + Missing, v.Message);
        Assert.Null(v.Summary);
        Assert.Empty(v.Errors);
    }

    [Fact]
    public void AC02_constants_are_defined_once_in_order()
    {
        Assert.Equal(new[] { "invoice_number", "vendor", "date", "net", "vat", "total" }, JsValidator.RequiredColumns());
        Assert.Equal(new[] { "Required field", "Duplicate invoice number", "Date format", "Numeric value", "Totals check" }, JsValidator.Rules());
    }
}
