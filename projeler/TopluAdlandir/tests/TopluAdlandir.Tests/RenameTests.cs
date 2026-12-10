using TopluAdlandir.Cli;
using TopluAdlandir.Core;

namespace TopluAdlandir.Tests;

public class RenameTests
{
    private static (int Code, string Out, string Err) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        int code = App.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public void Preview_DoesNotTouchFiles()
    {
        using var dir = new TempDirectory("a.jpg", "b.jpg");
        var (code, output, _) = Run(dir.Path, "--sablon", "tatil_{n:000}{ext}");

        Assert.Equal(0, code);
        Assert.Contains("tatil_001.jpg", output);
        Assert.Equal(new[] { "a.jpg", "b.jpg" }, dir.Names());
    }

    [Fact]
    public void Apply_RenamesOnlyFilteredFiles()
    {
        using var dir = new TempDirectory("a.jpg", "b.jpg", "not.txt");
        var (code, _, _) = Run(dir.Path, "--filtre", "*.jpg", "--sablon", "tatil_{n:000}{ext}", "--uygula");

        Assert.Equal(0, code);
        Assert.Equal(new[] { ".topluadlandir-geri-al.json", "not.txt", "tatil_001.jpg", "tatil_002.jpg" }, dir.Names());
        Assert.Equal("b.jpg", File.ReadAllText(dir.Combine("tatil_002.jpg")));
    }

    [Fact]
    public void Swap_IsDetectedAsCycleAndApplied()
    {
        using var dir = new TempDirectory("a.txt", "b.txt");
        // A swap cannot be expressed by a single rule, so it goes through the planner directly.
        var plan = RenamePlanner.Validate(dir.Path, new[] { ("a.txt", "b.txt"), ("b.txt", "a.txt") });
        Assert.False(plan.HasConflicts);
        Assert.All(plan.Moves, e => Assert.True(e.InCycle));

        RenameExecutor.Execute(plan);
        Assert.Equal("b.txt", File.ReadAllText(dir.Combine("a.txt")));
        Assert.Equal("a.txt", File.ReadAllText(dir.Combine("b.txt")));
    }

    [Fact]
    public void Chain_ShiftsFilesWithoutOverwriting()
    {
        using var dir = new TempDirectory("1.txt", "2.txt");
        var plan = RenamePlanner.Validate(dir.Path, new[] { ("1.txt", "2.txt"), ("2.txt", "3.txt") });
        Assert.False(plan.HasConflicts);

        RenameExecutor.Execute(plan);
        Assert.Equal(new[] { "2.txt", "3.txt" }, dir.Names());
        Assert.Equal("1.txt", File.ReadAllText(dir.Combine("2.txt")));
    }

    [Fact]
    public void DuplicateTargets_AreReportedAndNothingChanges()
    {
        using var dir = new TempDirectory("Foto 1.jpg", "foto 1.jpg");
        var (code, output, _) = Run(dir.Path, "--kucuk", "--uygula");

        Assert.Equal(1, code);
        Assert.Contains("ÇAKIŞMA", output);
        Assert.Equal(new[] { "Foto 1.jpg", "foto 1.jpg" }, dir.Names());
    }

    [Fact]
    public void ExistingTarget_IsAConflict()
    {
        using var dir = new TempDirectory("a.txt", "b.txt");
        var (code, output, _) = Run(dir.Path, "--filtre", "a.txt", "--bul", "a", "--degistir", "b", "--uygula");

        Assert.Equal(1, code);
        Assert.Contains("hedef mevcut", output);
    }

    [Fact]
    public void Undo_RestoresOriginalNames()
    {
        using var dir = new TempDirectory("Gül Bahçesi.txt", "Işık.txt");
        Assert.Equal(0, Run(dir.Path, "--turkce-temizle", "--kucuk", "--uygula").Code);
        Assert.Equal(new[] { ".topluadlandir-geri-al.json", "gul-bahcesi.txt", "isik.txt" }, dir.Names());

        Assert.Equal(0, Run("geri-al", dir.Path).Code);
        Assert.Equal(new[] { "Gül Bahçesi.txt", "Işık.txt" }, dir.Names());
    }

    [Fact]
    public void Undo_WithoutLog_Fails()
    {
        using var dir = new TempDirectory("a.txt");
        Assert.Equal(1, Run("geri-al", dir.Path).Code);
    }

    [Fact]
    public void UnknownOption_IsUsageError()
    {
        Assert.Equal(2, Run(".", "--bilinmeyen").Code);
    }

    [Fact]
    public void Help_Succeeds()
    {
        var (code, output, _) = Run("yardim");
        Assert.Equal(0, code);
        Assert.Contains("--sablon", output);
    }
}
