using System.Text.Json;
using KodSayaci;

namespace KodSayaci.Tests;

public sealed class ScannerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "kodsayaci-" + Guid.NewGuid().ToString("N"));

    public ScannerTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void Write(string relativePath, string content)
    {
        var full = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    [Fact]
    public void Scan_SkipsDefaultDirectoriesAndGitignoredPaths()
    {
        Write("src/a.cs", "int a;\n// c\n");
        Write("src/b.cs", "int b;\n");
        Write("bin/Debug/c.cs", "int c;\n");
        Write("node_modules/lib/x.js", "x();\n");
        Write("generated/g.cs", "int g;\n");
        Write("tools/run.py", "print(1)\n");
        Write("tools/secret.log.py", "print(2)\n");
        Write(".gitignore", "# comment\n/generated/\n*.log.py\n");

        var stats = Scanner.Scan(_root);

        var csharp = Assert.Single(stats, s => s.Language == "C#");
        Assert.Equal(2, csharp.Files);
        Assert.Equal(new LineCounts(2, 1, 0), csharp.Lines);

        var python = Assert.Single(stats, s => s.Language == "Python");
        Assert.Equal(1, python.Files);
        Assert.DoesNotContain(stats, s => s.Language == "JavaScript");
    }

    [Fact]
    public void Scan_SortsByCodeLinesDescending()
    {
        Write("a.py", "a = 1\n");
        Write("b.go", "package b\nfunc f() {}\nvar x = 1\n");

        var stats = Scanner.Scan(_root);

        Assert.Equal(new[] { "Go", "Python" }, stats.Select(s => s.Language));
    }

    [Fact]
    public void Formatters_ProduceExpectedShapes()
    {
        Write("a.py", "a = 1\n# note\n");
        var stats = Scanner.Scan(_root);

        var table = ReportFormatter.Table(stats);
        Assert.Contains("Python", table);
        Assert.Contains("Total", table);

        var markdown = ReportFormatter.Markdown(stats);
        Assert.StartsWith("| Language | Files | Code | Comment | Blank | Total |", markdown);
        Assert.Contains("| Python | 1 | 1 | 1 | 0 | 2 |", markdown);

        using var json = JsonDocument.Parse(ReportFormatter.Json(stats));
        Assert.Equal(1, json.RootElement.GetProperty("total").GetProperty("code").GetInt32());
        Assert.Equal("Python", json.RootElement.GetProperty("languages")[0].GetProperty("language").GetString());
    }
}

public class IgnoreRulesTests
{
    [Theory]
    [InlineData("*.tmp", "a/b/file.tmp", false, true)]
    [InlineData("*.tmp", "file.txt", false, false)]
    [InlineData("build/", "build", false, false)]
    [InlineData("build/", "x/build", true, true)]
    [InlineData("/dist", "dist", true, true)]
    [InlineData("/dist", "src/dist", true, false)]
    [InlineData("docs/**/*.md", "docs/a/b/c.md", false, true)]
    public void Patterns_MatchLikeGit(string pattern, string path, bool isDirectory, bool expected)
    {
        var rules = IgnoreRules.Parse(new[] { pattern });

        Assert.Equal(expected, rules.IsIgnored(path, isDirectory));
    }
}
