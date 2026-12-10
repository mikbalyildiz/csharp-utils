namespace Butce.Core;

/// <summary>Kind of a ledger entry.</summary>
public enum EntryType
{
    Income,
    Expense,
}

/// <summary>A single income or expense record.</summary>
public sealed class Entry
{
    public int Id { get; set; }
    public EntryType Type { get; set; }
    public decimal Amount { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
}

/// <summary>Everything persisted in the data file.</summary>
public sealed class Ledger
{
    public int LastId { get; set; }
    public List<Entry> Entries { get; set; } = new();

    /// <summary>Monthly spending limits keyed by category name.</summary>
    public Dictionary<string, decimal> Budgets { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Entry Add(EntryType type, decimal amount, string category, string description, DateOnly date)
    {
        var entry = new Entry
        {
            Id = ++LastId,
            Type = type,
            Amount = amount,
            Category = Normalize(category),
            Description = description.Trim(),
            Date = date,
        };
        Entries.Add(entry);
        return entry;
    }

    public bool Remove(int id) => Entries.RemoveAll(e => e.Id == id) > 0;

    public void SetBudget(string category, decimal limit) => Budgets[Normalize(category)] = limit;

    public IEnumerable<Entry> InMonth(YearMonth month) =>
        Entries.Where(e => e.Date.Year == month.Year && e.Date.Month == month.Month)
               .OrderBy(e => e.Date)
               .ThenBy(e => e.Id);

    public static string Normalize(string category) => category.Trim().ToLowerInvariant();
}
