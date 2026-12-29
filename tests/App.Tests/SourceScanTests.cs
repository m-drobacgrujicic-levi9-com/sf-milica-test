using System.Text.RegularExpressions;

namespace App.Tests;

public class SourceScanTests
{
    private static IEnumerable<string> Sources()
    {
        yield return RepoPaths.File("index.html");
        foreach (var f in Directory.GetFiles(RepoPaths.File("src"), "*.js"))
        {
            yield return f;
        }
    }

    private static void AssertNone(params string[] forbidden)
    {
        foreach (var file in Sources())
        {
            var text = File.ReadAllText(file);
            foreach (var token in forbidden)
            {
                Assert.False(text.Contains(token, StringComparison.Ordinal), $"{Path.GetFileName(file)} contains {token}");
            }
        }
    }

    [Fact]
    public void NFR02_no_network_calls() =>
        AssertNone("fetch(", "XMLHttpRequest", "WebSocket", "sendBeacon", "import(");

    [Fact]
    public void NFR02_NFR06_no_absolute_url_in_src_or_href()
    {
        var html = File.ReadAllText(RepoPaths.File("index.html"));
        Assert.DoesNotMatch(new Regex(@"(src|href)\s*=\s*[""']?\s*https?://", RegexOptions.IgnoreCase), html);
    }

    [Fact]
    public void NFR06_script_and_stylesheet_paths_are_relative_existing_files()
    {
        var html = File.ReadAllText(RepoPaths.File("index.html"));
        var refs = Regex.Matches(html, @"<(?:script[^>]*\ssrc|link[^>]*\shref)\s*=\s*""([^""]*)""", RegexOptions.IgnoreCase)
            .Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(new[] { "src/page.css", "src/invoice-validator.js", "src/page.js" }, refs);
        foreach (var r in refs)
        {
            Assert.False(Path.IsPathRooted(r) || r.Contains("://") || r.StartsWith("//") || r.StartsWith(".."), r);
            Assert.True(File.Exists(RepoPaths.File(r.Split('/'))), r);
        }
    }

    [Fact]
    public void NFR05_no_storage_or_cookies() =>
        AssertNone("localStorage", "sessionStorage", "indexedDB", "document.cookie");

    [Fact]
    public void THR01_no_html_injection_apis() =>
        AssertNone("innerHTML", "outerHTML", "insertAdjacentHTML", "document.write");

    [Fact]
    public void NFR06_no_package_json_in_root() =>
        Assert.False(File.Exists(RepoPaths.File("package.json")));

    [Fact]
    public void NFR06_no_require_or_import_statements_in_src()
    {
        foreach (var file in Directory.GetFiles(RepoPaths.File("src"), "*.js"))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotMatch(new Regex(@"\brequire\("), text);
            Assert.DoesNotMatch(new Regex(@"^\s*import\s", RegexOptions.Multiline), text);
        }
    }

    [Fact]
    public void AC05_csp_meta_tag_unchanged()
    {
        var html = File.ReadAllText(RepoPaths.File("index.html"));
        Assert.Contains(
            "<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; script-src 'self'; style-src 'self'; connect-src 'none'\">",
            html);
    }

    [Fact]
    public void AC05_css_loads_nothing()
    {
        var css = File.ReadAllText(RepoPaths.File("src", "page.css"));
        Assert.DoesNotContain("@import", css, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@font-face", css, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("url(", css, StringComparison.OrdinalIgnoreCase);
    }

    private static readonly Regex SvgBlock = new(@"<svg\b.*?</svg>|<svg\b[^>]*>.*\z", RegexOptions.Singleline | RegexOptions.IgnoreCase);
    private static readonly Regex LinkAttribute = new(@"\bhref\s*=", RegexOptions.IgnoreCase);

    // AC-11: what the CSP (style-src 'self') blocks, and what would load something into an SVG.
    private static List<string> InlineStyleAndSvgLinkProblems(string html, string js)
    {
        var problems = new List<string>();
        if (Regex.IsMatch(html, @"<style\b", RegexOptions.IgnoreCase)) problems.Add("html: <style");
        if (Regex.IsMatch(html, @"\bstyle\s*=", RegexOptions.IgnoreCase)) problems.Add("html: style=");
        if (Regex.IsMatch(js, @"setAttribute\(\s*(['""])style\1")) problems.Add("js: setAttribute('style'");
        if (js.Contains(".style.", StringComparison.Ordinal)) problems.Add("js: .style.");
        if (SvgBlock.Matches(html).Any(m => LinkAttribute.IsMatch(m.Value))) problems.Add("html: href= in svg");
        if (LinkAttribute.IsMatch(js)) problems.Add("js: href=");
        return problems;
    }

    [Fact]
    public void AC11_no_inline_style_or_svg_links()
    {
        var html = File.ReadAllText(RepoPaths.File("index.html"));
        var js = File.ReadAllText(RepoPaths.File("src", "page.js"));
        Assert.Empty(InlineStyleAndSvgLinkProblems(html, js));
    }

    [Theory]
    [InlineData("<svg style=\"color:red\">", "", "html: style=")]
    [InlineData("<style>.x{}</style>", "", "html: <style")]
    [InlineData("<svg><use href=\"https://icons.example/x.svg#up\"/></svg>", "", "html: href= in svg")]
    [InlineData("<svg><use xlink:href=\"#up\"/></svg>", "", "html: href= in svg")]
    [InlineData("", "node.setAttribute('style', 'width:1px')", "js: setAttribute('style'")]
    [InlineData("", "node.setAttribute(\"style\", 'width:1px')", "js: setAttribute('style'")]
    [InlineData("", "node.style.width = '1px'", "js: .style.")]
    [InlineData("", "s = '<use href=\"#a\"/>'", "js: href=")]
    public void AC11_scan_catches_examples(string html, string js, string expected) =>
        Assert.Contains(expected, InlineStyleAndSvgLinkProblems(html, js));

    [Fact]
    public void AC11_scan_passes_clean_svg_and_link_outside_svg() =>
        Assert.Empty(InlineStyleAndSvgLinkProblems(
            "<svg aria-hidden=\"true\" focusable=\"false\" viewBox=\"0 0 24 24\"><path d=\"M0 0\" fill=\"currentColor\"/></svg><link rel=\"stylesheet\" href=\"src/page.css\">",
            "node.className = 'x';"));
}
