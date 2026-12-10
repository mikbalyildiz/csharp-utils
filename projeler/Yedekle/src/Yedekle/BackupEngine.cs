using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

namespace Yedekle;

public sealed class BackupOptions
{
    public required string Source { get; init; }
    public required string Target { get; init; }
    public bool HashMode { get; init; }
    public bool Zip { get; init; }
    public bool DryRun { get; init; }
    public IReadOnlyList<string> Excludes { get; init; } = Array.Empty<string>();
}

public sealed class BackupSummary
{
    public string SnapshotName { get; set; } = "";
    public int ScannedFiles { get; set; }
    public int ChangedFiles { get; set; }
    public int UnchangedFiles { get; set; }
    public int LinkedFiles { get; set; }
    public int ExcludedItems { get; set; }
    public long TotalBytes { get; set; }
    public long CopiedBytes { get; set; }
    public TimeSpan Duration { get; set; }
}

/// <summary>Creates incremental snapshots of a source folder.</summary>
public sealed class BackupEngine
{
    private readonly TextWriter _log;
    private readonly Func<DateTime> _clock;

    public BackupEngine(TextWriter log, Func<DateTime>? clock = null)
    {
        _log = log;
        _clock = clock ?? (() => DateTime.Now);
    }

    public BackupSummary Run(BackupOptions options)
    {
        var watch = Stopwatch.StartNew();
        var source = Path.GetFullPath(options.Source);
        if (!Directory.Exists(source))
        {
            throw new DirectoryNotFoundException($"Kaynak klasör yok: {source}");
        }

        var store = new SnapshotStore(options.Target);
        var matcher = ExcludeMatcher.ForSource(source, options.Excludes);
        var summary = new BackupSummary();
        var files = Scan(source, matcher, summary);

        var previous = store.Latest();
        var previousFiles = previous?.Files.ToDictionary(f => f.Path, StringComparer.Ordinal)
                            ?? new Dictionary<string, ManifestEntry>(StringComparer.Ordinal);

        var now = _clock();
        var name = store.NewSnapshotName(now);
        summary.SnapshotName = name;
        var manifest = new Manifest
        {
            Name = name,
            CreatedUtc = now.ToUniversalTime(),
            Source = source,
            Zip = options.Zip,
            HashMode = options.HashMode,
        };

        _log.WriteLine($"{(options.DryRun ? "[kuru] " : "")}Yedek: {source} -> {store.SnapshotDir(name)}");
        _log.WriteLine($"  {files.Count} dosya bulundu" +
                       (previous is null ? ", önceki yedek yok (tam yedek)." : $", karşılaştırılan yedek: {previous.Name}"));

        var snapshotDir = store.SnapshotDir(name);
        ZipArchive? archive = null;
        if (!options.DryRun)
        {
            Directory.CreateDirectory(snapshotDir);
            if (options.Zip)
            {
                archive = ZipFile.Open(store.ZipPath(name), ZipArchiveMode.Create);
            }
        }

        try
        {
            var index = 0;
            foreach (var file in files)
            {
                index++;
                var entry = new ManifestEntry
                {
                    Path = file.RelativePath,
                    Size = file.Info.Length,
                    LastWriteUtc = file.Info.LastWriteTimeUtc,
                };
                summary.TotalBytes += entry.Size;
                if (options.HashMode)
                {
                    entry.Sha256 = ComputeSha256(file.Info.FullName);
                }

                previousFiles.TryGetValue(entry.Path, out var old);
                var changed = IsChanged(entry, old, options.HashMode);

                if (changed)
                {
                    summary.ChangedFiles++;
                    summary.CopiedBytes += entry.Size;
                    _log.WriteLine($"  [{index}/{files.Count}] {(old is null ? "+" : "~")} {entry.Path} ({Format.Bytes(entry.Size)})");
                    entry.Snapshot = name;
                    entry.Storage = StorageKind.Copied;
                    if (!options.DryRun)
                    {
                        StoreFile(store, name, file.Info, entry, archive);
                    }
                }
                else
                {
                    summary.UnchangedFiles++;
                    entry.Sha256 ??= old!.Sha256;
                    entry.Snapshot = old!.Snapshot;
                    entry.Storage = StorageKind.Reference;
                    if (!options.DryRun && !options.Zip && TryLink(store, name, old))
                    {
                        entry.Snapshot = name;
                        entry.Storage = StorageKind.Linked;
                        summary.LinkedFiles++;
                    }
                }

                manifest.Files.Add(entry);
            }
        }
        finally
        {
            archive?.Dispose();
        }

        summary.ScannedFiles = files.Count;
        manifest.CopiedFiles = summary.ChangedFiles;
        manifest.CopiedBytes = summary.CopiedBytes;

        if (!options.DryRun)
        {
            manifest.Save(store.ManifestPath(name));
        }

        summary.Duration = watch.Elapsed;
        PrintSummary(summary, options.DryRun);
        return summary;
    }

    /// <summary>Size and modification time decide by default; in hash mode the SHA-256 digest decides.</summary>
    public static bool IsChanged(ManifestEntry current, ManifestEntry? previous, bool hashMode)
    {
        if (previous is null || previous.Size != current.Size)
        {
            return true;
        }

        if (hashMode)
        {
            return previous.Sha256 is null || !string.Equals(previous.Sha256, current.Sha256, StringComparison.OrdinalIgnoreCase);
        }

        return previous.LastWriteUtc != current.LastWriteUtc;
    }

    public static string ComputeSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void StoreFile(SnapshotStore store, string name, FileInfo info, ManifestEntry entry, ZipArchive? archive)
    {
        if (archive is not null)
        {
            archive.CreateEntryFromFile(info.FullName, entry.Path, CompressionLevel.Optimal);
            return;
        }

        var destination = store.DataPath(name, entry.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Copy(info.FullName, destination, overwrite: true);
        File.SetLastWriteTimeUtc(destination, entry.LastWriteUtc);
    }

    private static bool TryLink(SnapshotStore store, string name, ManifestEntry old)
    {
        if (store.Load(old.Snapshot).Zip)
        {
            return false;
        }

        var existing = store.DataPath(old.Snapshot, old.Path);
        var destination = store.DataPath(name, old.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        return File.Exists(existing) && HardLink.TryCreate(existing, destination);
    }

    private sealed record SourceFile(string RelativePath, FileInfo Info);

    private static List<SourceFile> Scan(string root, ExcludeMatcher matcher, BackupSummary summary)
    {
        var result = new List<SourceFile>();
        var pending = new Stack<(DirectoryInfo Dir, string Prefix)>();
        pending.Push((new DirectoryInfo(root), ""));

        while (pending.Count > 0)
        {
            var (dir, prefix) = pending.Pop();
            foreach (var item in dir.EnumerateFileSystemInfos())
            {
                var relative = prefix + item.Name;
                if (matcher.IsExcluded(relative))
                {
                    summary.ExcludedItems++;
                    continue;
                }

                if (item is DirectoryInfo sub)
                {
                    // Do not follow symbolic links or junctions; they can point outside the source or loop.
                    if (!sub.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        pending.Push((sub, relative + "/"));
                    }
                }
                else if (item is FileInfo file && file.LinkTarget is null)
                {
                    result.Add(new SourceFile(relative, file));
                }
            }
        }

        result.Sort((a, b) => string.CompareOrdinal(a.RelativePath, b.RelativePath));
        return result;
    }

    private void PrintSummary(BackupSummary s, bool dryRun)
    {
        _log.WriteLine();
        _log.WriteLine(dryRun ? "Özet (kuru çalışma, hiçbir şey yazılmadı):" : $"Özet: {s.SnapshotName}");
        _log.WriteLine($"  Dosya       : {s.ScannedFiles} ({Format.Bytes(s.TotalBytes)})");
        _log.WriteLine($"  Değişen     : {s.ChangedFiles} ({Format.Bytes(s.CopiedBytes)} kopyalandı)");
        _log.WriteLine($"  Değişmeyen  : {s.UnchangedFiles} ({s.LinkedFiles} sabit bağlantı)");
        _log.WriteLine($"  Hariç       : {s.ExcludedItems}");
        _log.WriteLine($"  Süre        : {Format.Duration(s.Duration)}");
    }
}
