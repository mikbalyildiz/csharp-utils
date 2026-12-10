using Butce.Cli;
using Butce.Core;

namespace Butce.Tests;

public class BudgetTests
{
    private static readonly YearMonth December = new(2026, 12);

    [Fact]
    public void NoWarningWhileWithinLimit()
    {
        var ledger = new Ledger();
        ledger.SetBudget("market", 4000m);
        ledger.Add(EntryType.Expense, 4000m, "market", "", new DateOnly(2026, 12, 5));

        Assert.Empty(ReportBuilder.BudgetWarnings(ledger, December));
    }

    [Fact]
    public void WarnsWhenCategoryExceedsLimit()
    {
        var ledger = new Ledger();
        ledger.SetBudget("Market", 4000m);
        ledger.Add(EntryType.Expense, 2500m, "market", "", new DateOnly(2026, 12, 5));
        ledger.Add(EntryType.Expense, 1750.50m, "market", "", new DateOnly(2026, 12, 8));
        ledger.Add(EntryType.Expense, 9000m, "market", "", new DateOnly(2026, 11, 8));

        var warning = Assert.Single(ReportBuilder.BudgetWarnings(ledger, December));
        Assert.Equal("market", warning.Category);
        Assert.Equal(4250.50m, warning.Spent);
        Assert.Equal(250.50m, warning.Over);
    }

    [Fact]
    public void IncomeDoesNotCountTowardsBudget()
    {
        var ledger = new Ledger();
        ledger.SetBudget("market", 100m);
        ledger.Add(EntryType.Income, 500m, "market", "iade", new DateOnly(2026, 12, 5));

        Assert.Empty(ReportBuilder.BudgetWarnings(ledger, December));
    }

    [Fact]
    public void AddCommandPrintsWarningAndPersists()
    {
        var dir = Directory.CreateTempSubdirectory("butce-test");
        try
        {
            var data = Path.Combine(dir.FullName, "veri.json");
            var writer = new StringWriter();
            var app = new App(new Output(writer, useColor: false), () => new DateOnly(2026, 12, 10));

            Assert.Equal(0, app.Run(new[] { "butce", "koy", "market", "4000", "--veri", data }));
            Assert.Equal(0, app.Run(new[] { "ekle", "gider", "4500", "market", "--veri", data }));

            Assert.Contains("bütçesi aşıldı", writer.ToString());
            Assert.Contains("₺500,00", writer.ToString());

            var ledger = new LedgerStore(data).Load();
            Assert.Equal(4000m, ledger.Budgets["MARKET"]);
            Assert.Equal(new DateOnly(2026, 12, 10), Assert.Single(ledger.Entries).Date);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public void InvalidInputReturnsNonZero()
    {
        var writer = new StringWriter();
        var app = new App(new Output(writer, useColor: false), () => new DateOnly(2026, 12, 10));

        Assert.Equal(1, app.Run(new[] { "ekle", "gider", "abc", "market", "--veri", Path.GetTempFileName() }));
        Assert.Contains("Geçersiz tutar", writer.ToString());
    }
}
