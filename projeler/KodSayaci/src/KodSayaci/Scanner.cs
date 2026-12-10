namespace KodSayaci;

/// <summary>Aggregated counts for one language.</summary>
public sealed record LanguageStats(string Language, int Files, LineCounts Lines);

/// <summary>
/// Walks a directory tree, honours ignore rules and counts lines in parallel.
/// </summary>
public static class Scanner
{
    public static IReadOnlyList<LanguageStats> Scan(string root)
    {
        root = Path.GetFullPath(root);
        var rules = IgnoreRules.Load(root);
        var files = new List<(string Path, Language Language)>();
        Collect(root, root, rules, files);

        var perFile = files
            .AsParallel()
            .Select(file =>
            {
                using var reader = new StreamReader(file.Path);
                return (file.Language.Name, Counts: LineCounter.Count(reader, file.Language));
            })
            .ToList();

        return perFile
            .GroupBy(entry => entry.Name)
            .Select(group => new LanguageStats(
                group.Key,
                group.Count(),
                group.Aggregate(default(LineCounts), (sum, entry) => sum + entry.Counts)))
            .OrderByDescending(stats => stats.Lines.Code)
            .ThenBy(stats => stats.Language, StringComparer.Ordinal)
            .ToList();
    }

    private static void Collect(string root, string directory, IgnoreRules rules, List<(string, Language)> files)
    {
        IEnumerable<string> entries;
        try
        {
            entries = Directory.EnumerateFileSystemEntries(directory).OrderBy(e => e, StringComparer.Ordinal).ToList();
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }

        foreach (var entry in entries)
        {
            var relative = Path.GetRelativePath(root, entry).Replace('\\', '/');
            bool isDirectory = Directory.Exists(entry);

            if (rules.IsIgnored(relative, isDirectory))
                continue;

            if (isDirectory)
            {
                // Do not follow symbolic links; they can lead to cycles.
                if (new DirectoryInfo(entry).LinkTarget is null)
                    Collect(root, entry, rules, files);
            }
            else if (Language.FromPath(entry) is { } language)
            {
                files.Add((entry, language));
            }
        }
    }
}
