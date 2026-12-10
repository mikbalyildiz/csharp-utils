using System.IO.Compression;

namespace Yedekle;

/// <summary>
/// Gives access to the snapshots kept in a backup target folder.
/// Layout: <c>hedef/NAME/manifest.json</c> plus either <c>dosyalar/</c> or <c>yedek.zip</c>.
/// </summary>
public sealed class SnapshotStore
{
    public const string FilesFolder = "dosyalar";
    public const string ZipFileName = "yedek.zip";

    private readonly Dictionary<string, Manifest> _cache = new(StringComparer.Ordinal);

    public SnapshotStore(string root)
    {
        Root = Path.GetFullPath(root);
    }

    public string Root { get; }

    public string SnapshotDir(string name) => Path.Combine(Root, name);

    public string ManifestPath(string name) => Path.Combine(SnapshotDir(name), Manifest.FileName);

    public string ZipPath(string name) => Path.Combine(SnapshotDir(name), ZipFileName);

    public string DataPath(string name, string relativePath) =>
        Path.Combine(SnapshotDir(name), FilesFolder, ToNative(relativePath));

    /// <summary>Returns every complete snapshot, oldest first.</summary>
    public List<Manifest> List()
    {
        if (!Directory.Exists(Root))
        {
            return new List<Manifest>();
        }

        return Directory.EnumerateDirectories(Root)
            .Where(d => File.Exists(Path.Combine(d, Manifest.FileName)))
            .Select(d => Load(Path.GetFileName(d)))
            .OrderBy(m => m.CreatedUtc)
            .ThenBy(m => m.Name, StringComparer.Ordinal)
            .ToList();
    }

    public Manifest? Latest() => List().LastOrDefault();

    public Manifest Load(string name)
    {
        if (!_cache.TryGetValue(name, out var manifest))
        {
            var path = ManifestPath(name);
            if (!File.Exists(path))
            {
                throw new DirectoryNotFoundException($"Yedek bulunamadı: {name}");
            }
            manifest = Manifest.Load(path);
            _cache[name] = manifest;
        }
        return manifest;
    }

    public void Forget(string name) => _cache.Remove(name);

    /// <summary>Opens the stored bytes of an entry, wherever they physically live.</summary>
    public Stream OpenData(ManifestEntry entry)
    {
        var holder = Load(entry.Snapshot);
        if (!holder.Zip)
        {
            return File.OpenRead(DataPath(entry.Snapshot, entry.Path));
        }

        var archive = ZipFile.OpenRead(ZipPath(entry.Snapshot));
        var zipEntry = archive.GetEntry(entry.Path);
        if (zipEntry is null)
        {
            archive.Dispose();
            throw new FileNotFoundException($"'{entry.Path}' {entry.Snapshot} arşivinde yok.");
        }

        // Copy into memory so the archive can be closed right away.
        var buffer = new MemoryStream();
        using (var source = zipEntry.Open())
        {
            source.CopyTo(buffer);
        }
        archive.Dispose();
        buffer.Position = 0;
        return buffer;
    }

    /// <summary>Picks a folder name from the clock, adding a suffix if that minute is already taken.</summary>
    public string NewSnapshotName(DateTime localTime)
    {
        var baseName = localTime.ToString("yyyy-MM-dd_HHmm");
        var name = baseName;
        for (var i = 2; Directory.Exists(SnapshotDir(name)); i++)
        {
            name = $"{baseName}_{i}";
        }
        return name;
    }

    public static string ToNative(string relativePath) =>
        relativePath.Replace('/', Path.DirectorySeparatorChar);
}
