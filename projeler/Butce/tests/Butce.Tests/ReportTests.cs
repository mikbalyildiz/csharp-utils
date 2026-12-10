using Butce.Core;

namespace Butce.Tests;

public class ReportTests
{
    private static readonly YearMonth December = new(2026, 12);

    private static Ledger SampleLedger()
    {
        var ledger = new Ledger();
        ledger.Add(EntryType.Income, 30000m, "maas", "", new DateOnly(2026, 11, 1));
        ledger.Add(EntryType.Expense, 2000m, "market", "", new DateOnly(2026, 11, 15));
        ledger.Add(EntryType.Income, 30000m, "maas", "", new DateOnly(2026, 12, 1));
        ledger.Add(EntryType.Expense, 1500m, "market", "", new DateOnly(2026, 12, 5));
        ledger.Add(EntryType.Expense, 1000m, "Market", "", new DateOnly(2026, 12, 9));
        ledger.Add(EntryType.Expense, 7500m, "kira", "", new DateOnly(2026, 12, 1));
        ledger.Add(EntryType.Expense, 999m, "market", "", new DateOnly(2027, 1, 1));
        return ledger;
    }

    [Fact]
    public void Build_ComputesTotalsAndBalance()
    {
        var report = ReportBuilder.Build(SampleLedger(), December);

        Assert.Equal(30000m, report.Income);
        Assert.Equal(10000m, report.Expense);
        Assert.Equal(20000m, report.Balance);
    }

    [Fact]
    public void Build_GroupsCategoriesWithShares()
    {
        var report = ReportBuilder.Build(SampleLedger(), December);

        Assert.Collection(report.Categories,
            c => { Assert.Equal("kira", c.Category); Assert.Equal(7500m, c.Amount); Assert.Equal(0.75m, c.Share); },
            c => { Assert.Equal("market", c.Category); Assert.Equal(2500m, c.Amount); Assert.Equal(0.25m, c.Share); });
        Assert.Equal(1m, report.Categories.Sum(c => c.Share));
    }

    [Fact]
    public void Build_ComparesWithPreviousMonth()
    {
        var report = ReportBuilder.Build(SampleLedger(), December);

        Assert.Equal(30000m, report.PreviousIncome);
        Assert.Equal(2000m, report.PreviousExpense);
        Assert.Equal(4m, report.ExpenseChange);
        Assert.Equal(0m, report.IncomeChange);
    }

    [Fact]
    public void Build_EmptyMonthHasNoShareOrChange()
    {
        var report = ReportBuilder.Build(new Ledger(), December);

        Assert.Equal(0m, report.Balance);
        Assert.Empty(report.Categories);
        Assert.Null(report.ExpenseChange);
    }

    [Theory]
    [InlineData(0, "░░░░░░░░░░")]
    [InlineData(0.5, "█████░░░░░")]
    [InlineData(1, "██████████")]
    [InlineData(3, "██████████")]
    public void Bar_IsProportionalAndClamped(decimal share, string expected) =>
        Assert.Equal(expected, ReportBuilder.Bar(share, 10));
}
