using System.Text.Json;

namespace Yedekle;

/// <summary>Where the bytes of a file live inside a snapshot.</summary>
public static class StorageKind
{
    /// <summary>The file was copied into the snapshot because it changed.</summary>
    public const string Copied = "copied";

    /// <summary>The file was hard-linked to the copy held by an earlier snapshot.</summary>
    public const string Linked = "linked";

    /// <summary>The file is not stored here; <see cref="ManifestEntry.Snapshot"/> names the holder.</summary>
    public const string Reference = "reference";
}

/// <summary>One file recorded in a snapshot.</summary>
public sealed class ManifestEntry
{
    /// <summary>Path relative to the source root, always with forward slashes.</summary>
    public string Path { get; set; } = "";
    public long Size { get; set; }
    public DateTime LastWriteUtc { get; set; }
    public string? Sha256 { get; set; }

    /// <summary>Name of the snapshot whose storage holds the bytes of this file.</summary>
    public string Snapshot { get; set; } = "";
    public string Storage { get; set; } = StorageKind.Copied;
}

/// <summary>The description of a snapshot, saved as <c>manifest.json</c> in its folder.</summary>
public sealed class Manifest
{
    public const string FileName = "manifest.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public int Version { get; set; } = 1;
    public string Name { get; set; } = "";
    public DateTime CreatedUtc { get; set; }
    public string Source { get; set; } = "";
    public bool Zip { get; set; }
    public bool HashMode { get; set; }
    public int CopiedFiles { get; set; }
    public long CopiedBytes { get; set; }
    public List<ManifestEntry> Files { get; set; } = new();

    public long TotalBytes => Files.Sum(f => f.Size);

    public static Manifest Load(string path)
    {
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<Manifest>(stream, JsonOptions)
               ?? throw new InvalidDataException($"Manifest okunamadı: {path}");
    }

    public void Save(string path)
    {
        // Write to a temporary file first so an interrupted run never leaves a half-written manifest.
        var temp = path + ".tmp";
        using (var stream = File.Create(temp))
        {
            JsonSerializer.Serialize(stream, this, JsonOptions);
        }
        File.Move(temp, path, overwrite: true);
    }
}
