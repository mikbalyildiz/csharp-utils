using System.Text;
using System.Text.RegularExpressions;

namespace KodSayaci;

/// <summary>
/// A small subset of .gitignore semantics: comments, blank lines, "*", "?", "**",
/// trailing "/" for directories and leading "/" (or any inner "/") for anchoring.
/// Negated patterns ("!") are not supported and are skipped.
/// </summary>
public sealed class IgnoreRules
{
    /// <summary>Directories that are never worth counting.</summary>
    public static readonly IReadOnlySet<string> DefaultDirectories =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "node_modules", ".git" };

    private readonly List<(Regex Pattern, bool DirectoryOnly)> _rules = new();

    public static IgnoreRules Parse(IEnumerable<string> lines)
    {
        var rules = new IgnoreRules();
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith('!'))
                continue;

            bool directoryOnly = line.EndsWith('/');
            line = line.TrimEnd('/');

            bool anchored = line.Contains('/');
            line = line.TrimStart('/');
            if (line.Length == 0)
                continue;

            rules._rules.Add((ToRegex(line, anchored), directoryOnly));
        }
        return rules;
    }

    public static IgnoreRules Load(string root)
    {
        var path = Path.Combine(root, ".gitignore");
        return File.Exists(path) ? Parse(File.ReadAllLines(path)) : new IgnoreRules();
    }

    /// <summary>
    /// Tests a path relative to the scan root, using forward slashes.
    /// </summary>
    public bool IsIgnored(string relativePath, bool isDirectory)
    {
        var name = relativePath[(relativePath.LastIndexOf('/') + 1)..];
        if (isDirectory && DefaultDirectories.Contains(name))
            return true;

        foreach (var (pattern, directoryOnly) in _rules)
        {
            if (directoryOnly && !isDirectory)
                continue;
            if (pattern.IsMatch(relativePath))
                return true;
        }
        return false;
    }

    private static Regex ToRegex(string glob, bool anchored)
    {
        var builder = new StringBuilder(anchored ? "^" : "(^|/)");
        for (int i = 0; i < glob.Length; i++)
        {
            char c = glob[i];
            if (c == '*' && i + 1 < glob.Length && glob[i + 1] == '*')
            {
                builder.Append(".*");
                i++;
                if (i + 1 < glob.Length && glob[i + 1] == '/')
                    i++;
            }
            else if (c == '*')
                builder.Append("[^/]*");
            else if (c == '?')
                builder.Append("[^/]");
            else
                builder.Append(Regex.Escape(c.ToString()));
        }
        builder.Append('$');
        return new Regex(builder.ToString(), RegexOptions.CultureInvariant);
    }
}
