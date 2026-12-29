using System.Text.Json;
using Jint;

namespace App.Tests;

public record Node(string Tag, string ClassName, Dictionary<string, string> Attrs, string Text, List<Node> Children)
{
    public IEnumerable<Node> Descendants() => Children.SelectMany(c => c.Descendants().Prepend(c));

    public IEnumerable<Node> ByClass(string className) =>
        Descendants().Where(n => n.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(className));

    public IEnumerable<Node> ByTag(string tag) => Descendants().Where(n => n.Tag == tag);

    public string AllText() => Text;
}

/// <summary>Runs src/page.js against the fake DOM (FakeDom.js) in an engine from JsValidator.NewEngine().</summary>
public class PageHarness
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly Engine _engine = JsValidator.NewEngine();

    public PageHarness()
    {
        _engine.Execute(File.ReadAllText(RepoPaths.File("tests", "App.Tests", "FakeDom.js")));
        _engine.Execute(File.ReadAllText(RepoPaths.File("src", "page.js")));
    }

    public bool LastPreventDefault => _engine.Evaluate("__fake.lastPreventDefault()").AsBoolean();

    public int PendingReads => (int)_engine.Evaluate("__fake.pendingReads()").AsNumber();

    public void Choose(string name, long size, string? content = null) =>
        Call("__fake.change([f])", name, size, content);

    public void Drop(string name, long size, string? content = null) =>
        Call("__fake.drop([f])", name, size, content);

    public void DropNothing() => _engine.Evaluate("__fake.drop([])");

    public void DragOver() => _engine.Evaluate("__fake.dragover()");

    public void DragLeave() => _engine.Evaluate("__fake.dragleave()");

    public void FinishRead(int i, string text)
    {
        _engine.SetValue("t", text);
        _engine.Evaluate($"__fake.finishRead({i}, t)");
    }

    public void FailRead(int i) => _engine.Evaluate($"__fake.failRead({i})");

    public bool DropAreaHasClass(string c)
    {
        _engine.SetValue("c", c);
        return _engine.Evaluate("__fake.hasDropClass(c)").AsBoolean();
    }

    public Node Result() =>
        JsonSerializer.Deserialize<Node>(_engine.Evaluate("__fake.dumpResult()").AsString(), Json)!;

    private void Call(string expression, string name, long size, string? content)
    {
        _engine.SetValue("n", name);
        _engine.SetValue("s", size);
        _engine.SetValue("ct", content);
        _engine.Evaluate($"var f = {{ name: n, size: s, content: ct }}; {expression}");
    }
}
