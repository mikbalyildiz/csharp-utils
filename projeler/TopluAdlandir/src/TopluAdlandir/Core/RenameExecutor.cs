namespace TopluAdlandir.Core;

/// <summary>
/// Carries out a validated plan. Every file is first moved to a unique temporary
/// name and only then to its final name, so chains and cycles (a -> b, b -> a)
/// never overwrite each other.
/// </summary>
public static class RenameExecutor
{
    public const string TempPrefix = ".topluadlandir-tmp-";

    public static int Execute(RenamePlan plan)
    {
        if (plan.HasConflicts)
        {
            throw new InvalidOperationException("Plan çakışma içeriyor; hiçbir dosya değiştirilmedi.");
        }

        var moves = plan.Moves.ToList();
        var staged = new List<(PlanEntry Entry, string TempPath)>();

        try
        {
            foreach (var entry in moves)
            {
                string tempPath = Path.Combine(plan.Directory, TempPrefix + Guid.NewGuid().ToString("N"));
                File.Move(Path.Combine(plan.Directory, entry.OldName), tempPath);
                staged.Add((entry, tempPath));
            }
        }
        catch
        {
            // Put already staged files back before reporting the failure.
            foreach (var (entry, tempPath) in staged)
            {
                File.Move(tempPath, Path.Combine(plan.Directory, entry.OldName));
            }
            throw;
        }

        foreach (var (entry, tempPath) in staged)
        {
            File.Move(tempPath, Path.Combine(plan.Directory, entry.NewName));
        }

        return moves.Count;
    }
}
