namespace App.Tests;

public class DuplicateAndSummaryTests
{
    private const string Header = "invoice_number,vendor,date,net,vat,total\n";

    private static string Row(string number) => $"{number},Acme,2024-01-15,100.00,21.00,121.00\n";

    private static ValidationResult Validate(params string[] rows) =>
        JsValidator.ValidateCsv(Header + string.Concat(rows));

    private static (int Row, string Message)[] Duplicates(ValidationResult r) =>
        r.Errors.Where(e => e.Rule == "Duplicate invoice number").Select(e => (e.Row, e.Message)).ToArray();

    [Fact]
    public void AC05_different_numbers_have_no_error() =>
        Assert.Empty(Validate(Row("INV-1"), Row("INV-2")).Errors);

    [Fact]
    public void AC05_one_other_row()
    {
        var r = Validate(Row("INV-1"), Row("INV-1"));
        Assert.Equal(new[]
        {
            (2, "Invoice number 'INV-1' also appears in row 3."),
            (3, "Invoice number 'INV-1' also appears in row 2."),
        }, Duplicates(r));
        Assert.Equal(2, r.Errors.Count);
    }

    [Fact]
    public void AC05_several_other_rows_ascending()
    {
        var r = Validate(Row("INV-1"), Row("X-2"), Row("INV-1"), Row("X-3"), Row("X-4"), Row("INV-1"));
        Assert.Equal(new[]
        {
            (2, "Invoice number 'INV-1' also appears in rows 4, 7."),
            (4, "Invoice number 'INV-1' also appears in rows 2, 7."),
            (7, "Invoice number 'INV-1' also appears in rows 2, 4."),
        }, Duplicates(r));
    }

    [Fact]
    public void AC05_is_case_sensitive() =>
        Assert.Empty(Validate(Row("INV-1"), Row("inv-1")).Errors);

    [Fact]
    public void AC05_trims_and_shows_the_trimmed_number()
    {
        var r = Validate(Row(" INV-1"), Row("INV-1 "));
        Assert.Equal(new[]
        {
            (2, "Invoice number 'INV-1' also appears in row 3."),
            (3, "Invoice number 'INV-1' also appears in row 2."),
        }, Duplicates(r));
    }

    [Fact]
    public void AC05_empty_numbers_give_only_required_field_errors()
    {
        var r = Validate(Row(""), Row(""));
        Assert.Empty(Duplicates(r));
        Assert.Equal(2, r.Errors.Count);
        Assert.All(r.Errors, e => Assert.Equal("Required field", e.Rule));
    }

    [Fact]
    public void AC10_three_valid_rows()
    {
        var r = Validate(Row("A"), Row("B"), Row("C"));
        Assert.Equal("checked", r.Status);
        Assert.Equal(3, r.Summary!.TotalRows);
        Assert.Equal(3, r.Summary.ValidRows);
        Assert.Equal(0, r.Summary.RowsWithErrors);
        Assert.Equal(5, r.Summary.PerRule.Count);
        Assert.All(r.Summary.PerRule.Values, n => Assert.Equal(0, n));
        Assert.Equal("All 3 rows are valid.", r.Message);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void AC10_blank_line_is_not_a_row_but_counts_in_row_numbers()
    {
        var r = JsValidator.ValidateCsv(Header + Row("A") + "\n" + "B,,2024-01-15,100.00,21.00,121.00\n");
        Assert.Equal(2, r.Summary!.TotalRows);
        Assert.Equal(1, r.Summary.ValidRows);
        Assert.Equal(1, r.Summary.RowsWithErrors);
        Assert.Null(r.Message);
        var e = Assert.Single(r.Errors);
        Assert.Equal(4, e.Row);
        Assert.Equal("B", e.InvoiceNumber);
    }

    [Fact]
    public void AC10_row_with_three_errors_counts_once()
    {
        var r = Validate(Row("A"), "B,,2024-13-01,100.00,21.00,\n");
        Assert.Equal(2, r.Summary!.TotalRows);
        Assert.Equal(1, r.Summary.ValidRows);
        Assert.Equal(1, r.Summary.RowsWithErrors);
        Assert.Equal(3, r.Errors.Count);
        Assert.Equal(2, r.Summary.PerRule["Required field"]);
        Assert.Equal(1, r.Summary.PerRule["Date format"]);
    }

    [Fact]
    public void AC10_errors_are_sorted_by_row_then_rule_order()
    {
        var r = Validate("B,Acme,2024-13-01,100.00,21.00,121.00\n", "B,,2024-01-15,100.00,21.00,121.00\n");
        Assert.Equal(
            new[] { (2, "Duplicate invoice number"), (2, "Date format"), (3, "Required field"), (3, "Duplicate invoice number") },
            r.Errors.Select(e => (e.Row, e.Rule)).ToArray());
        Assert.Equal(2, r.Summary!.RowsWithErrors);
        Assert.Equal(2, r.Summary.PerRule["Duplicate invoice number"]);
    }

    [Fact]
    public void AC10_invoice_number_is_empty_when_the_row_has_none()
    {
        var r = Validate(Row(""));
        Assert.Equal("", Assert.Single(r.Errors).InvoiceNumber);
    }
}
