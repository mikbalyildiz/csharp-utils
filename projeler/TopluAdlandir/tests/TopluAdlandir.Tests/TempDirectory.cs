namespace TopluAdlandir.Tests;

/// <summary>A throwaway directory that removes itself when the test finishes.</summary>
public sealed class TempDirectory : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "topluadlandir-" + Guid.NewGuid().ToString("N"));

    public TempDirectory(params string[] files)
    {
        Directory.CreateDirectory(Path);
        foreach (string file in files)
        {
            // Each file holds its own original name so moves can be verified by content.
            File.WriteAllText(Combine(file), file);
        }
    }

    public string Combine(string name) => System.IO.Path.Combine(Path, name);

    public string[] Names() => Directory.GetFiles(Path).Select(System.IO.Path.GetFileName).Cast<string>()
        .OrderBy(n => n, StringComparer.Ordinal).ToArray();

    public void Dispose()
    {
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
