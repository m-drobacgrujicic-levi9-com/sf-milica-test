using System.Text.RegularExpressions;
using App.Tests;

namespace App.E2ETests;

public class E2ESourceScanTests
{
    // Built from parts so that this file does not contain the tokens it looks for.
    private static readonly string[] ForbiddenTokens =
    {
        "Thread" + ".Sleep", "Task" + ".Delay", "WaitForTimeout" + "Async",
    };

    private static readonly Regex TimeoutNumber = new(@"Timeout\w*\s*[=(:]\s*(\d[\d_]*)", RegexOptions.Compiled);

    private static IEnumerable<string> ProjectSources()
    {
        var folder = RepoPaths.File("tests", "App.E2ETests");
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{separator}obj{separator}") && !f.Contains($"{separator}bin{separator}"))
            .Where(f => Path.GetFileName(f) != nameof(E2ESourceScanTests) + ".cs");
    }

    [Fact]
    public void NFR03_no_fixed_sleeps_or_long_timeouts()
    {
        var sources = ProjectSources().ToList();
        Assert.NotEmpty(sources);
        var problems = new List<string>();
        foreach (var file in sources)
        {
            var text = File.ReadAllText(file);
            problems.AddRange(ForbiddenTokens.Where(text.Contains).Select(t => $"{Path.GetFileName(file)}: {t}"));
            foreach (Match m in TimeoutNumber.Matches(text))
            {
                if (long.Parse(m.Groups[1].Value.Replace("_", "")) > 10_000)
                    problems.Add($"{Path.GetFileName(file)}: {m.Value}");
            }
        }
        Assert.Empty(problems);
    }
}
