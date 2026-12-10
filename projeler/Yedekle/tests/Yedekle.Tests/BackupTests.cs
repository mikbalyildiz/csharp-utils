namespace Yedekle.Tests;

public sealed class BackupTests : IDisposable
{
    private readonly TempDir _temp = new();
    private DateTime _now = new(2026, 12, 10, 21, 5, 0);

    private string Source => _temp.Combine("kaynak");
    private string Target => _temp.Combine("hedef");

    public void Dispose() => _temp.Dispose();

    private BackupSummary Backup(bool hash = false, bool zip = false, bool dryRun = false, params string[] excludes)
    {
        _now = _now.AddMinutes(1);
        var engine = new BackupEngine(TextWriter.Null, () => _now);
        return engine.Run(new BackupOptions
        {
            Source = Source,
            Target = Target,
            HashMode = hash,
            Zip = zip,
            DryRun = dryRun,
            Excludes = excludes,
        });
    }

    [Fact]
    public void FirstBackupCopiesEverything_SecondCopiesOnlyChangedFiles()
    {
        _temp.Write("kaynak/a.txt", "alpha");
        _temp.Write("kaynak/alt/b.txt", "beta");

        var first = Backup();
        Assert.Equal(2, first.ChangedFiles);
        Assert.Equal("2026-12-10_2106", first.SnapshotName);

        _temp.Write("kaynak/a.txt", "alpha 2", new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
        var second = Backup();

        Assert.Equal(1, second.ChangedFiles);
        Assert.Equal(1, second.UnchangedFiles);
        var manifest = new SnapshotStore(Target).Load(second.SnapshotName);
        var b = manifest.Files.Single(f => f.Path == "alt/b.txt");
        Assert.Contains(b.Storage, new[] { StorageKind.Linked, StorageKind.Reference });
    }

    [Fact]
    public void SizeAndTimeModeSeesTouchedFile_HashModeDoesNot()
    {
        _temp.Write("kaynak/a.txt", "same content");
        Backup(hash: true);

        _temp.Write("kaynak/a.txt", "same content", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(0, Backup(hash: true, dryRun: true).ChangedFiles);
        Assert.Equal(1, Backup(dryRun: true).ChangedFiles);
    }

    [Fact]
    public void DryRunWritesNothing()
    {
        _temp.Write("kaynak/a.txt", "alpha");

        var summary = Backup(dryRun: true);

        Assert.Equal(1, summary.ChangedFiles);
        Assert.False(Directory.Exists(Target));
    }

    [Fact]
    public void ExcludePatternsAndIgnoreFileAreHonoured()
    {
        _temp.Write("kaynak/keep.txt", "k");
        _temp.Write("kaynak/scratch.tmp", "t");
        _temp.Write("kaynak/node_modules/lib/x.js", "x");
        _temp.Write("kaynak/src/bin/out.dll", "d");
        _temp.Write("kaynak/docs/draft.md", "d");
        _temp.Write("kaynak/.yedekignore", "# local rules\ndocs/draft.md\n");

        var summary = Backup(excludes: new[] { "*.tmp", "node_modules", "bin" });

        var paths = new SnapshotStore(Target).Load(summary.SnapshotName).Files.Select(f => f.Path).ToList();
        Assert.Equal(new[] { ".yedekignore", "keep.txt" }, paths);
    }

    [Theory]
    [InlineData("*.tmp", "a/b/c.tmp", true)]
    [InlineData("*.tmp", "a/b/c.txt", false)]
    [InlineData("obj", "src/obj", true)]
    [InlineData("docs/*.md", "docs/a.md", true)]
    [InlineData("docs/*.md", "docs/sub/a.md", false)]
    [InlineData("docs/**.md", "docs/sub/a.md", true)]
    [InlineData("?.log", "a.log", true)]
    public void ExcludeMatcherFollowsGlobRules(string pattern, string path, bool excluded)
    {
        Assert.Equal(excluded, new ExcludeMatcher(new[] { pattern }).IsExcluded(path));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RestoreReproducesTheSourceExactly(bool zip)
    {
        _temp.Write("kaynak/a.txt", "alpha");
        _temp.Write("kaynak/alt/derin/b.txt", "beta");
        Backup(zip: zip);
        var modified = new DateTime(2026, 5, 5, 5, 5, 4, DateTimeKind.Utc);
        _temp.Write("kaynak/a.txt", "alpha changed", modified);
        var last = Backup(zip: zip);

        var output = _temp.Combine("geri");
        Restorer.Restore(new SnapshotStore(Target), last.SnapshotName, output, dryRun: false, TextWriter.Null);

        Assert.Equal("alpha changed", File.ReadAllText(Path.Combine(output, "a.txt")));
        Assert.Equal("beta", File.ReadAllText(Path.Combine(output, "alt", "derin", "b.txt")));
        Assert.Equal(modified, File.GetLastWriteTimeUtc(Path.Combine(output, "a.txt")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RetentionKeepsNewestSnapshotsAndTheyStayRestorable(bool zip)
    {
        _temp.Write("kaynak/sabit.txt", "never changes");
        for (var i = 0; i < 4; i++)
        {
            _temp.Write("kaynak/sayac.txt", $"run {i}", new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(i));
            Backup(zip: zip);
        }

        var store = new SnapshotStore(Target);
        var before = store.List().Select(m => m.Name).ToList();

        var deleted = Retention.Prune(store, keep: 2, dryRun: false, TextWriter.Null);

        Assert.Equal(before.Take(2), deleted);
        var remaining = new SnapshotStore(Target).List().Select(m => m.Name).ToList();
        Assert.Equal(before.Skip(2), remaining);

        foreach (var name in remaining)
        {
            var output = _temp.Combine("geri-" + name);
            Restorer.Restore(new SnapshotStore(Target), name, output, dryRun: false, TextWriter.Null);
            Assert.Equal("never changes", File.ReadAllText(Path.Combine(output, "sabit.txt")));
        }
    }

    [Fact]
    public void RetentionDryRunDeletesNothing()
    {
        _temp.Write("kaynak/a.txt", "a");
        Backup();
        Backup();

        var deleted = Retention.Prune(new SnapshotStore(Target), keep: 1, dryRun: true, TextWriter.Null);

        Assert.Single(deleted);
        Assert.Equal(2, new SnapshotStore(Target).List().Count);
    }

    [Fact]
    public void HelpCommandSucceeds()
    {
        var output = new StringWriter();
        Assert.Equal(0, Cli.Run(new[] { "yardim" }, output, TextWriter.Null));
        Assert.Contains("geri-yukle", output.ToString());
    }
}
