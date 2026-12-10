using System.Text.Json;

namespace TopluAdlandir.Core;

/// <summary>
/// Records the last applied batch inside the target directory so it can be reversed
/// with "geri-al". Only the most recent batch is kept.
/// </summary>
public static class UndoLog
{
    public const string FileName = ".topluadlandir-geri-al.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public sealed record Item(string Eski, string Yeni);

    public static void Write(RenamePlan plan)
    {
        var items = plan.Moves.Select(e => new Item(e.OldName, e.NewName)).ToList();
        File.WriteAllText(Path.Combine(plan.Directory, FileName), JsonSerializer.Serialize(items, JsonOptions));
    }

    /// <summary>Builds the reverse plan from the undo file, or returns null if there is none.</summary>
    public static RenamePlan? LoadReversePlan(string directory)
    {
        directory = Path.GetFullPath(directory);
        string path = Path.Combine(directory, FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        var items = JsonSerializer.Deserialize<List<Item>>(File.ReadAllText(path)) ?? new List<Item>();
        var pairs = items.Select(i => (i.Yeni, i.Eski)).ToList();
        return RenamePlanner.Validate(directory, pairs);
    }

    public static void Delete(string directory)
    {
        File.Delete(Path.Combine(Path.GetFullPath(directory), FileName));
    }
}
