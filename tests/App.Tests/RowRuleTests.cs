namespace App.Tests;

public class RowRuleTests
{
    private const string Header = "invoice_number,vendor,date,net,vat,total\n";

    private static string[] Messages(string row) =>
        JsValidator.ValidateCsv(Header + row).Errors.Select(e => e.Message).ToArray();

    [Theory]
    [InlineData("INV-1,Acme,2024-01-15,100.00,21.00,121.00")]
    [InlineData("INV-1,Acme,2024-01-18,250.50,52.61,303.11")]
    [InlineData("INV-1,Acme,2024-01-18,1.00,0.00,1.00,extra")]
    [InlineData("INV-9,Acme,2024-02-25,-100.00,-21.00,-121.00")]
    public void AC01_AC04_AC08_valid_rows_have_no_errors(string row) => Assert.Empty(Messages(row));

    [Fact]
    public void AC01_short_row_misses_total() =>
        Assert.Equal(new[] { "Required field 'total' is empty." }, Messages("INV-1,Acme,2024-01-18,1.00,0.00"));

    [Theory]
    [InlineData("INV-1,,2024-01-15,100.00,21.00,121.00", "vendor")]
    [InlineData("INV-1,\"  \",2024-01-15,100.00,21.00,121.00", "vendor")]
    public void AC04_empty_vendor(string row, string column) =>
        Assert.Equal(new[] { $"Required field '{column}' is empty." }, Messages(row));

    [Fact]
    public void AC04_two_empty_columns_in_column_order() =>
        Assert.Equal(
            new[] { "Required field 'invoice_number' is empty.", "Required field 'total' is empty." },
            Messages(",Acme,2024-01-15,100.00,21.00,"));

    [Theory]
    [InlineData("2024-01-15")]
    [InlineData("2024-02-29")]
    [InlineData("2000-02-29")]
    public void AC06_valid_dates(string date) =>
        Assert.Empty(Messages($"INV-1,Acme,{date},1.00,0.00,1.00"));

    [Theory]
    [InlineData("1900-02-29")]
    [InlineData("2023-02-29")]
    [InlineData("2024-02-30")]
    [InlineData("2024-04-31")]
    [InlineData("2024-13-01")]
    [InlineData("2024-00-10")]
    [InlineData("2024-01-00")]
    [InlineData("15/02/2024")]
    [InlineData("2024-2-5")]
    [InlineData("2024-01-15T10:00")]
    public void AC06_invalid_dates(string date) =>
        Assert.Equal(new[] { $"Date '{date}' is not a valid date in YYYY-MM-DD format." },
            Messages($"INV-1,Acme,{date},1.00,0.00,1.00"));

    [Theory]
    [InlineData("1250.50")]
    [InlineData("1250")]
    [InlineData("-100.00")]
    public void AC07_valid_net(string net) =>
        Assert.Empty(Messages($"INV-1,Acme,2024-01-15,{net},0.00,{net}"));

    [Theory]
    [InlineData("abc", "abc")]
    [InlineData("\"1,250.50\"", "1,250.50")]
    [InlineData("\"1250,50\"", "1250,50")]
    [InlineData("1e3", "1e3")]
    [InlineData("+5", "+5")]
    [InlineData(".5", ".5")]
    [InlineData("5.", "5.")]
    [InlineData("- 5", "- 5")]
    public void AC07_invalid_net(string cell, string value) =>
        Assert.Equal(new[] { $"Value '{value}' in column 'net' is not a valid number." },
            Messages($"INV-1,Acme,2024-01-15,{cell},0.00,1.00"));

    [Fact]
    public void AC07_invalid_vat() =>
        Assert.Equal(new[] { "Value 'abc' in column 'vat' is not a valid number." },
            Messages("INV-1,Acme,2024-01-15,1.00,abc,1.00"));

    [Fact]
    public void AC07_invalid_total() =>
        Assert.Equal(new[] { "Value '1e3' in column 'total' is not a valid number." },
            Messages("INV-1,Acme,2024-01-15,1.00,0.00,1e3"));

    [Theory]
    [InlineData("100.00,21.00,121.00")]
    [InlineData("100.00,21.00,121.01")]
    [InlineData("100.00,21.00,120.99")]
    [InlineData("0.10,0.20,0.30")]
    [InlineData("-100.00,-21.00,-121.00")]
    public void AC08_passes(string amounts) => Assert.Empty(Messages($"INV-1,Acme,2024-01-15,{amounts}"));

    [Theory]
    [InlineData("100.00,21.00,121.02", "net + vat = 121.00 but total is 121.02 (difference 0.02, allowed 0.01).")]
    [InlineData("100.000,21.000,121.011", "net + vat = 121.000 but total is 121.011 (difference 0.011, allowed 0.01).")]
    [InlineData("100,21,120", "net + vat = 121.00 but total is 120.00 (difference 1.00, allowed 0.01).")]
    [InlineData("1200.00,252.00,1500.00", "net + vat = 1452.00 but total is 1500.00 (difference 48.00, allowed 0.01).")]
    [InlineData("-1.00,0.50,0.50", "net + vat = -0.50 but total is 0.50 (difference 1.00, allowed 0.01).")]
    public void AC08_fails(string amounts, string message) =>
        Assert.Equal(new[] { message }, Messages($"INV-1,Acme,2024-01-15,{amounts}"));

    [Theory]
    [InlineData("INV-12,,2024-13-01,100.00,21.00,",
        "Required field 'vendor' is empty.|Required field 'total' is empty.|Date '2024-13-01' is not a valid date in YYYY-MM-DD format.")]
    [InlineData("INV-8,Wayne,2024-02-20,abc,21.00,121.00", "Value 'abc' in column 'net' is not a valid number.")]
    [InlineData("INV-5,Acme,2024-02-30,x,21.00,999.00",
        "Date '2024-02-30' is not a valid date in YYYY-MM-DD format.|Value 'x' in column 'net' is not a valid number.")]
    [InlineData("INV-6,Acme,2024-02-30,100.00,21.00,200.00",
        "Date '2024-02-30' is not a valid date in YYYY-MM-DD format.|net + vat = 121.00 but total is 200.00 (difference 79.00, allowed 0.01).")]
    [InlineData("INV-7,Acme,,abc,21.00,121.00",
        "Required field 'date' is empty.|Value 'abc' in column 'net' is not a valid number.")]
    public void AC09_errors_in_rule_order(string row, string expected) =>
        Assert.Equal(expected.Split('|'), Messages(row));
}
