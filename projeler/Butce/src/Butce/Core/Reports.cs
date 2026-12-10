namespace Butce.Core;

public sealed record CategoryTotal(string Category, decimal Amount, decimal Share);

public sealed record BudgetWarning(string Category, decimal Limit, decimal Spent)
{
    public decimal Over => Spent - Limit;
}

public sealed record MonthlyReport(
    YearMonth Month,
    decimal Income,
    decimal Expense,
    IReadOnlyList<CategoryTotal> Categories,
    decimal PreviousIncome,
    decimal PreviousExpense,
    IReadOnlyList<BudgetWarning> Warnings)
{
    public decimal Balance => Income - Expense;
    public decimal PreviousBalance => PreviousIncome - PreviousExpense;

    /// <summary>Relative expense change against the previous month, or null when there is no baseline.</summary>
    public decimal? ExpenseChange => PreviousExpense == 0 ? null : (Expense - PreviousExpense) / PreviousExpense;

    /// <summary>Relative income change against the previous month, or null when there is no baseline.</summary>
    public decimal? IncomeChange => PreviousIncome == 0 ? null : (Income - PreviousIncome) / PreviousIncome;
}

/// <summary>Pure calculations over a ledger; no console or file access.</summary>
public static class ReportBuilder
{
    public static MonthlyReport Build(Ledger ledger, YearMonth month)
    {
        var current = ledger.InMonth(month).ToList();
        var previous = ledger.InMonth(month.Previous()).ToList();

        var income = Sum(current, EntryType.Income);
        var expense = Sum(current, EntryType.Expense);

        var categories = current
            .Where(e => e.Type == EntryType.Expense)
            .GroupBy(e => e.Category)
            .Select(g => new CategoryTotal(
                g.Key,
                g.Sum(e => e.Amount),
                expense == 0 ? 0 : Math.Round(g.Sum(e => e.Amount) / expense, 4)))
            .OrderByDescending(c => c.Amount)
            .ThenBy(c => c.Category, StringComparer.Ordinal)
            .ToList();

        return new MonthlyReport(
            month,
            income,
            expense,
            categories,
            Sum(previous, EntryType.Income),
            Sum(previous, EntryType.Expense),
            BudgetWarnings(ledger, month));
    }

    /// <summary>Returns every category whose spending in the month exceeds its limit.</summary>
    public static IReadOnlyList<BudgetWarning> BudgetWarnings(Ledger ledger, YearMonth month)
    {
        var spent = ledger.InMonth(month)
            .Where(e => e.Type == EntryType.Expense)
            .GroupBy(e => e.Category, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount), StringComparer.OrdinalIgnoreCase);

        return ledger.Budgets
            .Select(b => new BudgetWarning(b.Key, b.Value, spent.GetValueOrDefault(b.Key)))
            .Where(w => w.Spent > w.Limit)
            .OrderBy(w => w.Category, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Renders a proportional bar of block characters.</summary>
    public static string Bar(decimal share, int width = 20)
    {
        var filled = (int)Math.Round(Math.Clamp(share, 0m, 1m) * width, MidpointRounding.AwayFromZero);
        return new string('█', filled) + new string('░', width - filled);
    }

    private static decimal Sum(IEnumerable<Entry> entries, EntryType type) =>
        entries.Where(e => e.Type == type).Sum(e => e.Amount);
}
