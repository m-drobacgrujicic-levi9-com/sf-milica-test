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
}
