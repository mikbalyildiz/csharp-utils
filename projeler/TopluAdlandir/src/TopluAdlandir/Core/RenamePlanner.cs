namespace TopluAdlandir.Core;

/// <summary>
/// Builds a rename plan from the options and validates it as a whole:
/// duplicate targets, clashes with files that stay in place, invalid names and cycles.
/// </summary>
public static class RenamePlanner
{
    public static RenamePlan Build(RenameOptions options)
    {
        string directory = Path.GetFullPath(options.Directory);
        if (!System.IO.Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Dizin bulunamadı: {directory}");
        }

        // Ordinal sorting keeps the {n} counter stable across runs and platforms.
        var files = System.IO.Directory.GetFiles(directory, options.Filter)
            .Select(Path.GetFileName)
            .Cast<string>()
            .Where(name => !name.Equals(UndoLog.FileName, StringComparison.Ordinal))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var pairs = new List<(string Old, string New)>();
        int counter = 1;
        foreach (string name in files)
        {
            pairs.Add((name, Transform(name, options, counter++, File.GetLastWriteTime(Path.Combine(directory, name)))));
        }

        return Validate(directory, pairs);
    }

    public static string Transform(string fileName, RenameOptions options, int counter, DateTime fileDate)
    {
        string result = fileName;

        if (options.Find is not null)
        {
            result = TextRules.FindReplace(result, options.Find, options.Replace, options.UseRegex);
        }

        if (options.Template is not null)
        {
            string extension = Path.GetExtension(result);
            string stem = Path.GetFileNameWithoutExtension(result);
            result = TextRules.ApplyTemplate(options.Template, stem, extension, counter, fileDate);
        }

        result = options.Case switch
        {
            CaseMode.Lower => TextRules.ToTurkishLower(result),
            CaseMode.Upper => TextRules.ToTurkishUpper(result),
            _ => result
        };

        if (options.CleanTurkish)
        {
            result = TextRules.CleanTurkish(result);
        }

        return result;
    }

    /// <summary>
    /// Validates a list of (old, new) pairs against the directory contents.
    /// Shared by the normal flow and by undo, so both obey the same safety rules.
    /// </summary>
    public static RenamePlan Validate(string directory, IReadOnlyList<(string Old, string New)> pairs)
    {
        var plan = new RenamePlan { Directory = directory };
        foreach (var (oldName, newName) in pairs)
        {
            plan.Entries.Add(new PlanEntry
            {
                OldName = oldName,
                NewName = newName,
                Status = oldName == newName ? EntryStatus.Unchanged : EntryStatus.Rename
            });
        }

        // Names that will be vacated because their file is moving elsewhere.
        var movingSources = new HashSet<string>(plan.Moves.Select(e => e.OldName), StringComparer.Ordinal);

        foreach (var entry in plan.Moves)
        {
            if (!IsValidName(entry.NewName))
            {
                Fail(entry, "geçersiz ad");
            }
            else if (!File.Exists(Path.Combine(directory, entry.OldName)))
            {
                Fail(entry, "kaynak yok");
            }
        }

        // Two or more files heading for the same name.
        foreach (var group in plan.Entries.GroupBy(e => e.NewName, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            foreach (var entry in group.Where(e => e.Status != EntryStatus.Unchanged))
            {
                Fail(entry, "aynı hedef");
            }
        }

        // A target already on disk is only fine if that file is itself moving away.
        foreach (var entry in plan.Moves.ToList())
        {
            string target = Path.Combine(directory, entry.NewName);
            bool occupied = File.Exists(target) || System.IO.Directory.Exists(target);
            if (occupied && !movingSources.Contains(entry.NewName))
            {
                Fail(entry, "hedef mevcut");
            }
        }

        MarkCycles(plan);
        return plan;
    }

    private static void MarkCycles(RenamePlan plan)
    {
        var next = plan.Moves.ToDictionary(e => e.OldName, e => e.NewName, StringComparer.Ordinal);
        foreach (var entry in plan.Moves)
        {
            // Walk the chain old -> new -> new... and see whether it returns to the start.
            string current = entry.NewName;
            for (int steps = 0; steps <= next.Count && next.TryGetValue(current, out var following); steps++)
            {
                if (current == entry.OldName)
                {
                    break;
                }
                current = following;
            }

            if (current == entry.OldName)
            {
                entry.InCycle = true;
                entry.Note = "döngü";
            }
        }
    }

    private static bool IsValidName(string name)
    {
        return !string.IsNullOrWhiteSpace(name)
            && name != "." && name != ".."
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
            && name.IndexOfAny(new[] { '/', '\\' }) < 0;
    }

    private static void Fail(PlanEntry entry, string reason)
    {
        entry.Status = EntryStatus.Conflict;
        entry.Note = reason;
    }
}
