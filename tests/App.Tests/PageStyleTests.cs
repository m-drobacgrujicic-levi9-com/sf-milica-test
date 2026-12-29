using System.Text.RegularExpressions;

namespace App.Tests;

public class PageStyleTests
{
    private record Rule(string Selector, Dictionary<string, string> Declarations)
    {
        public string[] Selectors => Selector.Split(',').Select(x => x.Trim()).ToArray();
        public string this[string name] => Declarations[name];
    }

    private static readonly string Css = Regex.Replace(
        File.ReadAllText(RepoPaths.File("src", "page.css")), @"/\*.*?\*/", "", RegexOptions.Singleline);

    private const string ReducedMotion = "@media (prefers-reduced-motion: reduce)";

    // Cuts the at-rule that starts with `header` out of css; returns the rest and the block body.
    private static (string Outside, string Body) SplitAtRule(string css, string header)
    {
        var start = css.IndexOf(header, StringComparison.Ordinal);
        Assert.True(start >= 0, header + " block missing");
        var open = css.IndexOf('{', start);
        var depth = 0;
        var i = open;
        do
        {
            depth += css[i] == '{' ? 1 : css[i] == '}' ? -1 : 0;
            i++;
        } while (depth > 0);
        return (css.Remove(start, i - start), css.Substring(open + 1, i - open - 2));
    }

    private static (string Outside, string MediaBody) SplitReducedMotion() =>
        SplitAtRule(SplitAtRule(Css, "@keyframes spin").Outside, ReducedMotion);

    private static List<Rule> ParseRules(string css) =>
        Regex.Matches(css, @"([^{}@]+)\{([^{}]*)\}").Select(m => new Rule(
            Regex.Replace(m.Groups[1].Value.Trim(), @"\s+", " "),
            m.Groups[2].Value.Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(d => d.Split(':', 2)).Where(p => p.Length == 2)
                .ToDictionary(p => p[0].Trim(), p => p[1].Trim()))).ToList();

    private static readonly List<Rule> TopRules = ParseRules(SplitReducedMotion().Outside);

    private static Rule RuleWith(params string[] selectors) =>
        TopRules.Single(r => selectors.All(r.Selectors.Contains));

    private static string Color(string selector, string property) =>
        TopRules.Last(r => r.Selectors.Contains(selector) && r.Declarations.ContainsKey(property))[property];

    private static double Luminance(string hex)
    {
        if (hex.Length == 4)
        {
            hex = "#" + string.Concat(hex.Skip(1).Select(c => $"{c}{c}"));
        }
        var rgb = Enumerable.Range(0, 3).Select(i => Convert.ToInt32(hex.Substring(1 + 2 * i, 2), 16) / 255.0)
            .Select(c => c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4)).ToArray();
        return 0.2126 * rgb[0] + 0.7152 * rgb[1] + 0.0722 * rgb[2];
    }

    private static double Contrast(string a, string b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    [Fact]
    public void AC01_shared_button_rule()
    {
        var rule = RuleWith("button", ".button");
        Assert.Equal("0.5rem", rule["border-radius"]);
        Assert.Equal("0.6rem 1.2rem", rule["padding"]);
        Assert.Equal("2.75rem", rule["min-height"]);
        Assert.Equal("600", rule["font-weight"]);
        Assert.Equal("0", rule["border"]);
        Assert.Equal("pointer", rule["cursor"]);
        Assert.Equal("#b35900", rule["background"]);
        Assert.Equal("#fff", rule["color"]);

        var html = File.ReadAllText(RepoPaths.File("index.html"));
        var buttons = Regex.Matches(html, @"<button\b[^>]*>|<[a-z]+\b[^>]*\bclass=""[^""]*\bbutton\b[^""]*""[^>]*>");
        Assert.NotEmpty(buttons);
        foreach (Match m in buttons)
        {
            var isButton = m.Value.StartsWith("<button");
            Assert.True(isButton ? rule.Selectors.Contains("button") : rule.Selectors.Contains(".button"), m.Value);
        }
    }

    [Fact]
    public void AC02_hover_focus_disabled_rules()
    {
        var hover = RuleWith("button:hover", ".button:hover");
        Assert.Equal("#8f4700", hover["background"]);
        Assert.Equal("#fff", hover["color"]);

        var focus = RuleWith("button:focus-visible", "input[type=\"file\"]:focus-visible + .button");
        Assert.Equal("3px solid #0b4f9c", focus["outline"]);

        var disabled = RuleWith("button:disabled", ".button[aria-disabled=\"true\"]",
            "input[type=\"file\"]:disabled + .button");
        Assert.Equal("not-allowed", disabled["cursor"]);
        Assert.Equal("#d9d9d9", disabled["background"]);
        Assert.Equal("#595959", disabled["color"]);

        Assert.True(TopRules.IndexOf(disabled) > TopRules.IndexOf(hover), "disabled rule must come after hover rule");
    }

    private static (string Text, string Background) Pair(string name)
    {
        var body = Color("body", "color");
        var page = Color("body", "background");
        var card = Color(".card", "background");
        return name switch
        {
            "button" => (Color("button", "color"), Color("button", "background")),
            "button hover" => (Color("button:hover", "color"), Color("button:hover", "background")),
            "button disabled" => (Color("button:disabled", "color"), Color("button:disabled", "background")),
            "body on page" => (body, page),
            "body on card" => (body, card),
            "tile number on card" => (Color(".tile-value", "color"), card),
            "chip number on card" => (Color(".rule-chip-count", "color"), card),
            "h1 on card" => (Color("h1", "color"), card),
            "muted on card" => (Color(".muted", "color"), card),
            "drop area dragging" => (body, Color(".drop-area.over", "background")),
            "error message" => (Color(".message-error", "color"), Color(".message-error", "background")),
            "success banner" => (Color(".banner-success", "color"), Color(".banner-success", "background")),
            "valid number" => (Color(".tile-valid .tile-value", "color"), Color(".tile", "background")),
            "errors number" => (Color(".tile-errors .tile-value", "color"), Color(".tile", "background")),
            "th" => (body, Color("th", "background")),
            "zebra row" => (body, Color("tbody tr:nth-child(even)", "background")),
            "rule badge" => (Color(".rule-badge", "color"), Color(".rule-badge", "background")),
            _ => throw new ArgumentException(name),
        };
    }

    public static IEnumerable<object[]> Pairs() => new[]
    {
        "button", "button hover", "button disabled", "body on page", "body on card", "tile number on card",
        "chip number on card", "h1 on card", "muted on card", "drop area dragging", "error message",
        "success banner", "valid number", "errors number", "th", "zebra row", "rule badge",
    }.Select(n => new object[] { n });

    [Theory]
    [MemberData(nameof(Pairs))]
    public void AC10_colour_pairs_reach_contrast(string name)
    {
        var (text, background) = Pair(name);
        Assert.True(Contrast(text, background) >= 4.5, $"{name}: {text} on {background} = {Contrast(text, background):F2}");
    }

    [Fact]
    public void AC10_focus_outline_reaches_3_to_1()
    {
        foreach (var background in new[] { Color(".card", "background"), Color("body", "background") })
        {
            foreach (var selector in new[] { ":focus-visible", "button:focus-visible" })
            {
                var colour = Regex.Match(Color(selector, "outline"), "#[0-9a-fA-F]{3,6}").Value;
                Assert.True(Contrast(colour, background) >= 3.0, selector + " on " + background);
            }
        }
    }

    [Fact]
    public void AC03_ratio_formula()
    {
        Assert.Equal(4.83, Math.Round(Contrast("#ffffff", "#b35900"), 2));
        var lighter = Math.Round(Contrast("#ffffff", "#c25e00"), 2);
        Assert.Equal(4.29, lighter);
        Assert.True(lighter < 4.5);
        Assert.Equal(4.54, Math.Round(Contrast("#767676", "#ffffff"), 2));
    }

    [Fact]
    public void AC05_states_and_reduced_motion()
    {
        Assert.Contains("@keyframes spin", Css);
        Assert.Contains("spin", RuleWith(".spinner")["animation"]);
        var error = RuleWith(".message-error");
        Assert.Equal("#8a1c1c", error["color"]);
        Assert.Equal("#fdecea", error["background"]);
        Assert.True(error.Declarations.ContainsKey("border-left"));
        var ok = RuleWith(".banner-success");
        Assert.Equal("#0b5d1e", ok["color"]);
        Assert.Equal("#e7f4ea", ok["background"]);
        Assert.DoesNotContain(TopRules, r => r.Selectors.Contains(".success"));

        var (outside, body) = SplitReducedMotion();
        var inside = ParseRules(body).Single();
        Assert.Equal(new[] { "*", "*::before", "*::after" }, inside.Selectors);
        Assert.Equal("none !important", inside["animation"]);
        Assert.Equal("none !important", inside["transition"]);

        foreach (Match m in Regex.Matches(outside, @"transition\s*:\s*([^;}]+)"))
        {
            var ms = Regex.Matches(m.Groups[1].Value, @"(\d+(?:\.\d+)?)(ms|s)\b")
                .Select(t => double.Parse(t.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)
                    * (t.Groups[2].Value == "s" ? 1000 : 1));
            Assert.All(ms, v => Assert.True(v <= 150, m.Value));
        }
    }

    private static readonly string Html = File.ReadAllText(RepoPaths.File("index.html"));

    private const string SvgAttrs = @"<svg aria-hidden=""true"" focusable=""false""[^>]*>";

    [Fact]
    public void AC02_card_and_header()
    {
        var main = Regex.Match(Html, @"<main>(.*)</main>", RegexOptions.Singleline).Groups[1].Value;
        Assert.Single(Regex.Matches(main, @"class=""card"""));
        var header = Regex.Match(main, @"<header>(.*?)</header>", RegexOptions.Singleline).Groups[1].Value;
        Assert.Matches(SvgAttrs, header);
        Assert.Matches(@"<h1>Invoice CSV checker</h1>", header);
        Assert.Contains("The file stays on this computer. It is checked in your browser and is never sent anywhere.", header);
        Assert.Equal("#f4f6f9", Color("body", "background"));
        Assert.Equal("#fff", Color(".card", "background"));
    }

    [Fact]
    public void AC03_one_drop_zone()
    {
        Assert.Single(Regex.Matches(Html, @"id=""drop-area"""));
        var zone = Regex.Match(Html, @"<div id=""drop-area""[^>]*>(.*?)</div>", RegexOptions.Singleline).Groups[1].Value;
        Assert.Matches(SvgAttrs, zone);
        Assert.Contains("Drag your CSV here or", zone);
        Assert.Matches(@"<label class=""button"" for=""file-input"">browse</label>", zone);
        Assert.Matches(@"<p id=""file-limits"" class=""muted"">\.csv files only, up to 10 MB</p>", zone);
        var input = Regex.Match(Html, @"<input\b[^>]*id=""file-input""[^>]*>").Value;
        Assert.Contains("accept=\".csv\"", input);
        Assert.Contains("aria-describedby=\"file-limits\"", input);
        Assert.DoesNotContain("chooser", Html);
        Assert.Single(Regex.Matches(Html, @"<input\b[^>]*type=""file"""));
    }

    [Fact]
    public void AC04_drop_zone_and_focus_rules()
    {
        var over = RuleWith(".drop-area.over");
        Assert.Equal("#0b4f9c", over["border-color"]);
        Assert.Equal("#e6f0fb", over["background"]);
        var focus = RuleWith("button:focus-visible", "input[type=\"file\"]:focus-visible + .button");
        Assert.Equal("3px solid #0b4f9c", focus["outline"]);
        Assert.Equal("2px", focus["outline-offset"]);
    }

    [Fact]
    public void AC08_tile_and_chip_colours()
    {
        foreach (var selector in new[] { ".tile", ".rule-chip" })
        {
            var rule = RuleWith(selector, selector == ".tile" ? ".rule-chip" : ".tile");
            Assert.Equal("#fff", rule["background"]);
            Assert.StartsWith("1px solid", rule["border"]);
        }
        Assert.Equal("#1a1a1a", Color(".tile-value", "color"));
        Assert.Equal("#1a1a1a", Color(".rule-chip-count", "color"));
        Assert.Equal("#0b5d1e", Color(".tile-valid .tile-value", "color"));
        Assert.Equal("#b00020", Color(".tile-errors .tile-value", "color"));
        Assert.Contains("flex-wrap: wrap", Css);
        Assert.DoesNotContain(TopRules, r => r.Selectors.Contains(".summary"));
        foreach (var colour in new[] { "#1a1a1a", "#0b5d1e", "#b00020" })
        {
            Assert.True(Contrast(colour, "#fff") >= 4.5, colour);
        }
    }

    [Fact]
    public void AC08_table_colours()
    {
        Assert.Equal("#f6f8fb", Color("tbody tr:nth-child(even)", "background"));
        Assert.Equal("sticky", Color("th", "position"));
        Assert.Equal("0", Color("th", "top"));
        Assert.Equal("#e6f0fb", Color("th", "background"));
        var wrap = RuleWith(".table-wrap");
        Assert.Equal("auto", wrap["overflow"]);
        Assert.Equal("70vh", wrap["max-height"]);
        var badge = RuleWith(".rule-badge");
        Assert.Equal("#0b4f9c", badge["color"]);
        Assert.Equal("#e6f0fb", badge["background"]);
        Assert.Equal("1px solid #0b4f9c", badge["border"]);
    }
}
