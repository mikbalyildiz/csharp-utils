using System.IO.Compression;

namespace Yedekle;

/// <summary>Deletes old snapshots while keeping the newest ones intact.</summary>
public static class Retention
{
    /// <returns>The names of the snapshots that were (or, in a dry run, would be) deleted.</returns>
    public static List<string> Prune(SnapshotStore store, int keep, bool dryRun, TextWriter log)
    {
        if (keep < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(keep), "--sakla en az 1 olmalı.");
        }

        var all = store.List();
        var doomed = all.Take(Math.Max(0, all.Count - keep)).ToList();
        var kept = all.Skip(doomed.Count).ToList();
        var doomedNames = doomed.Select(m => m.Name).ToHashSet(StringComparer.Ordinal);

        if (doomed.Count == 0)
        {
            log.WriteLine($"Silinecek yedek yok ({all.Count} yedek, sınır {keep}).");
            return new List<string>();
        }

        // A kept snapshot may still reference bytes stored in a snapshot about to be deleted.
        // Those bytes are moved into the oldest kept snapshot that needs them; later ones point there.
        var moved = new Dictionary<(string Snapshot, string Path), string>();
        foreach (var manifest in kept)
        {
            var dirty = false;
            ZipArchive? archive = null;
            try
            {
                foreach (var entry in manifest.Files.Where(e => doomedNames.Contains(e.Snapshot)))
                {
                    var key = (entry.Snapshot, entry.Path);
                    if (moved.TryGetValue(key, out var holder))
                    {
                        entry.Snapshot = holder;
                        dirty = true;
                        continue;
                    }

                    log.WriteLine($"  {entry.Path}: {entry.Snapshot} -> {manifest.Name} taşınıyor");
                    if (!dryRun)
                    {
                        if (manifest.Zip)
                        {
                            archive ??= ZipFile.Open(store.ZipPath(manifest.Name), ZipArchiveMode.Update);
                            using var input = store.OpenData(entry);
                            using var output = archive.CreateEntry(entry.Path, CompressionLevel.Optimal).Open();
                            input.CopyTo(output);
                        }
                        else
                        {
                            var destination = store.DataPath(manifest.Name, entry.Path);
                            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                            using (var input = store.OpenData(entry))
                            using (var output = File.Create(destination))
                            {
                                input.CopyTo(output);
                            }
                            File.SetLastWriteTimeUtc(destination, entry.LastWriteUtc);
                        }
                    }

                    moved[key] = manifest.Name;
                    entry.Snapshot = manifest.Name;
                    entry.Storage = StorageKind.Copied;
                    dirty = true;
                }
            }
            finally
            {
                archive?.Dispose();
            }

            if (dirty && !dryRun)
            {
                manifest.Save(store.ManifestPath(manifest.Name));
            }
        }

        foreach (var manifest in doomed)
        {
            log.WriteLine($"{(dryRun ? "[kuru] " : "")}Siliniyor: {manifest.Name}");
            if (!dryRun)
            {
                Directory.Delete(store.SnapshotDir(manifest.Name), recursive: true);
                store.Forget(manifest.Name);
            }
        }

        log.WriteLine($"{doomed.Count} yedek silindi, {kept.Count} yedek saklandı.");
        return doomed.Select(m => m.Name).ToList();
    }
}
