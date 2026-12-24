// AC-15 checklist: each required case and the test method that proves it.
//   Required field pass / fail ........ RowRuleTests.AC01_AC04_AC08_valid_rows_have_no_errors / AC04_empty_vendor
//   Duplicate invoice number pass / fail  DuplicateAndSummaryTests.AC05_different_numbers_have_no_error / AC05_one_other_row
//   Date format pass / fail ........... RowRuleTests.AC06_valid_dates / AC06_invalid_dates
//   Numeric value pass / fail ......... RowRuleTests.AC07_valid_net / AC07_invalid_net
//   Totals check pass / fail .......... RowRuleTests.AC08_passes / AC08_fails
//   A row with several errors ......... RowRuleTests.AC09_errors_in_rule_order, DuplicateAndSummaryTests.AC10_row_with_three_errors_counts_once
//   A missing header column ........... HeaderTests.AC02_missing_columns_are_one_file_error
//   An empty file ..................... EmptyFileTests.AC03_empty_and_header_only
//   A quoted field with a comma ....... ParsingTests.AC01_quoted_comma_is_one_value, SampleFileTests.AC11_AC15_sample_file_errors (row 3)
//   A credit note (negative amounts) .. RowRuleTests.AC01_AC04_AC08_valid_rows_have_no_errors (INV-9 row), SampleFileTests.AC11_AC15_sample_file_errors (row 10)
namespace App.Tests;

public class SampleFileTests
{
    private static ValidationResult Validate() =>
        JsValidator.ValidateCsv(File.ReadAllText(RepoPaths.File("samples", "sample-invoices.csv")));

    [Fact]
    public void AC11_AC15_sample_file_summary()
    {
        var r = Validate();
        Assert.Equal("checked", r.Status);
        Assert.Null(r.Message);
        Assert.Equal(14, r.Summary!.TotalRows);
        Assert.Equal(6, r.Summary.ValidRows);
        Assert.Equal(8, r.Summary.RowsWithErrors);
        Assert.Equal(
            new Dictionary<string, int>
            {
                ["Required field"] = 3,
                ["Duplicate invoice number"] = 2,
                ["Date format"] = 3,
                ["Numeric value"] = 1,
                ["Totals check"] = 1,
            },
            r.Summary.PerRule);
    }

    [Fact]
    public void AC11_AC15_sample_file_errors()
    {
        var expected = new[]
        {
            new RowError(5, "INV-1004", "Date format", "Date '2024-02-30' is not a valid date in YYYY-MM-DD format."),
            new RowError(7, "INV-1006", "Required field", "Required field 'vendor' is empty."),
            new RowError(8, "INV-1007", "Date format", "Date '15/02/2024' is not a valid date in YYYY-MM-DD format."),
            new RowError(9, "INV-1008", "Numeric value", "Value 'abc' in column 'net' is not a valid number."),
            new RowError(11, "INV-1010", "Duplicate invoice number", "Invoice number 'INV-1010' also appears in row 12."),
            new RowError(12, "INV-1010", "Duplicate invoice number", "Invoice number 'INV-1010' also appears in row 11."),
            new RowError(13, "INV-1011", "Totals check", "net + vat = 1452.00 but total is 1500.00 (difference 48.00, allowed 0.01)."),
            new RowError(14, "INV-1012", "Required field", "Required field 'vendor' is empty."),
            new RowError(14, "INV-1012", "Required field", "Required field 'total' is empty."),
            new RowError(14, "INV-1012", "Date format", "Date '2024-13-01' is not a valid date in YYYY-MM-DD format."),
        };
        Assert.Equal(expected, Validate().Errors);
    }
}
