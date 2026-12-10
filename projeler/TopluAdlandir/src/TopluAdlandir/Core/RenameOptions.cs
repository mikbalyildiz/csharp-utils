namespace TopluAdlandir.Core;

/// <summary>
/// The full set of rules that describe how every matching file should be renamed.
/// Rules are applied in a fixed order: find/replace, template, case, Turkish cleanup.
/// </summary>
public sealed class RenameOptions
{
    public string Directory { get; set; } = ".";
    public string Filter { get; set; } = "*";
    public string? Find { get; set; }
    public string Replace { get; set; } = string.Empty;
    public bool UseRegex { get; set; }
    public string? Template { get; set; }
    public CaseMode Case { get; set; } = CaseMode.None;
    public bool CleanTurkish { get; set; }
    public bool Apply { get; set; }
}

public enum CaseMode
{
    None,
    Lower,
    Upper
}
