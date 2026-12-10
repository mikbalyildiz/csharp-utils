namespace TopluAdlandir.Core;

public enum EntryStatus
{
    Unchanged,
    Rename,
    Conflict
}

/// <summary>One row of the plan: a source name, its proposed target and the verdict.</summary>
public sealed class PlanEntry
{
    public required string OldName { get; init; }
    public required string NewName { get; init; }
    public EntryStatus Status { get; set; }
    public string? Note { get; set; }
    public bool InCycle { get; set; }
}

public sealed class RenamePlan
{
    public required string Directory { get; init; }
    public List<PlanEntry> Entries { get; } = new();

    public bool HasConflicts => Entries.Any(e => e.Status == EntryStatus.Conflict);
    public IEnumerable<PlanEntry> Moves => Entries.Where(e => e.Status == EntryStatus.Rename);
}
