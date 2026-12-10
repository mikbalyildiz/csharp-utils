using System.Text.RegularExpressions;

namespace Yedekle;

/// <summary>
/// Decides which files and folders are left out of a backup.
/// A pattern without a slash matches any single file or folder name (for example <c>*.tmp</c> or <c>bin</c>);
/// a pattern with a slash matches the path relative to the source root (for example <c>docs/draft/*</c>).
/// <c>*</c> stays within one path segment, <c>**</c> crosses segments and <c>?</c> is one character.
/// </summary>
public sealed class ExcludeMatcher
{
    public const string IgnoreFileName = ".yedekignore";

    private readonly List<Regex> _nameRules = new();
    private readonly List<Regex> _pathRules = new();

    public ExcludeMatcher(IEnumerable<string> patterns)
    {
        var options = RegexOptions.CultureInvariant | (OperatingSystem.IsWindows() ? RegexOptions.IgnoreCase : RegexOptions.None);
        foreach (var raw in patterns)
        {
            var pattern = raw.Trim().Replace('\\', '/').TrimEnd('/');
            if (pattern.Length == 0)
            {
                continue;
            }

            var target = pattern.Contains('/') ? _pathRules : _nameRules;
            target.Add(new Regex(GlobToRegex(pattern.TrimStart('/')), options));
        }
    }

    public int Count => _nameRules.Count + _pathRules.Count;

    /// <summary>Splits a <c>--haric</c> value such as <c>"*.tmp;node_modules;bin"</c>.</summary>
    public static IEnumerable<string> Split(string? value) =>
        (value ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Reads patterns from an ignore file, one per line; blank lines and <c>#</c> comments are skipped.</summary>
    public static IEnumerable<string> ReadIgnoreFile(string path)
    {
        if (!File.Exists(path))
        {
            return Array.Empty<string>();
        }

        return File.ReadAllLines(path)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('#'))
            .ToList();
    }

    /// <summary>Builds the matcher for a source folder from command-line patterns plus its ignore file.</summary>
    public static ExcludeMatcher ForSource(string source, IEnumerable<string> extraPatterns) =>
        new(extraPatterns.Concat(ReadIgnoreFile(Path.Combine(source, IgnoreFileName))));

    /// <param name="relativePath">Path relative to the source root, using forward slashes.</param>
    public bool IsExcluded(string relativePath)
    {
        var name = relativePath[(relativePath.LastIndexOf('/') + 1)..];
        return _nameRules.Any(r => r.IsMatch(name)) || _pathRules.Any(r => r.IsMatch(relativePath));
    }

    private static string GlobToRegex(string glob)
    {
        var escaped = Regex.Escape(glob)
            .Replace(@"\*\*", "\u0001")
            .Replace(@"\*", "[^/]*")
            .Replace(@"\?", "[^/]")
            .Replace("\u0001", ".*");
        return "^" + escaped + "$";
    }
}
