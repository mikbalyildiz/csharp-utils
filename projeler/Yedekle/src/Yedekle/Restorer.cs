namespace Yedekle;

/// <summary>Rebuilds a folder from a snapshot.</summary>
public static class Restorer
{
    public static (int Files, long Bytes) Restore(SnapshotStore store, string snapshotName, string destination, bool dryRun, TextWriter log)
    {
        var manifest = store.Load(snapshotName);
        var root = Path.GetFullPath(destination);
        var rootWithSeparator = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        long bytes = 0;
        var index = 0;

        log.WriteLine($"{(dryRun ? "[kuru] " : "")}Geri yükleme: {manifest.Name} -> {root}");
        foreach (var entry in manifest.Files)
        {
            index++;
            var target = Path.GetFullPath(Path.Combine(root, SnapshotStore.ToNative(entry.Path)));

            // Refuse paths that would escape the destination folder (for example "../" in a tampered manifest).
            if (!target.StartsWith(rootWithSeparator, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Geçersiz yol: {entry.Path}");
            }

            log.WriteLine($"  [{index}/{manifest.Files.Count}] {entry.Path} ({Format.Bytes(entry.Size)})");
            bytes += entry.Size;
            if (dryRun)
            {
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using (var input = store.OpenData(entry))
            using (var output = File.Create(target))
            {
                input.CopyTo(output);
            }
            File.SetLastWriteTimeUtc(target, entry.LastWriteUtc);
        }

        return (manifest.Files.Count, bytes);
    }
}
