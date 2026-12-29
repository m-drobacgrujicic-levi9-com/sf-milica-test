using System.Text.Json;
using Jint;
using Jint.Native;

namespace App.Tests;

public record Summary(int TotalRows, int ValidRows, int RowsWithErrors, Dictionary<string, int> PerRule);

public record RowError(int Row, string InvoiceNumber, string Rule, string Message);

public record ValidationResult(string Status, string? Message, Summary? Summary, List<RowError> Errors);

public record FileCheck(bool Ok, string? Message);

public record CsvRecord(int Line, List<string> Values);

public record ParseResult(bool Ok, string? Message, List<CsvRecord>? Records);

/// <summary>The only place that makes a Jint engine. Each call runs in a new engine.</summary>
public static class JsValidator
{
    private static readonly Prepared<Acornima.Ast.Script> Script = Engine.PrepareScript(
        File.ReadAllText(RepoPaths.File("src", "invoice-validator.js")));

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static ValidationResult ValidateCsv(string text) => Call<ValidationResult>("validateCsv(a)", text);

    public static ParseResult ParseCsv(string text) => Call<ParseResult>("parseCsv(a)", text);

    public static FileCheck CheckFile(string name, long size) => Call<FileCheck>("checkFile(a, b)", name, size);

    public static List<string> Rules() => Call<List<string>>("RULES");

    public static List<string> RequiredColumns() => Call<List<string>>("REQUIRED_COLUMNS");

    public static Engine NewEngine()
    {
        var engine = new Engine();
        engine.Execute(Script);
        return engine;
    }

    private static T Call<T>(string expression, params object[] args)
    {
        var engine = NewEngine();
        if (args.Length > 0) engine.SetValue("a", args[0]);
        if (args.Length > 1) engine.SetValue("b", args[1]);
        var json = engine.Evaluate($"JSON.stringify(InvoiceCsv.{expression})").AsString();
        return JsonSerializer.Deserialize<T>(json, Json)!;
    }
}
