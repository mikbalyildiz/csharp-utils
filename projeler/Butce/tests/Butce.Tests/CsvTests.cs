using Butce.Core;

namespace Butce.Tests;

public class CsvTests
{
    [Fact]
    public void RoundTrip_PreservesEntries()
    {
        var ledger = new Ledger();
        ledger.Add(EntryType.Income, 30000m, "maas", "Aralık maaşı", new DateOnly(2026, 12, 1));
        ledger.Add(EntryType.Expense, 1234.50m, "market", "süt, ekmek ve \"organik\" yumurta", new DateOnly(2026, 12, 5));
        ledger.Add(EntryType.Expense, 99.99m, "ulasim", "satır\nsonu", new DateOnly(2026, 12, 6));

        var parsed = CsvFile.Read(CsvFile.Write(ledger.Entries));

        Assert.Equal(ledger.Entries.Count, parsed.Count);
        for (var i = 0; i < parsed.Count; i++)
        {
            var expected = ledger.Entries[i];
            Assert.Equal(expected.Type, parsed[i].Type);
            Assert.Equal(expected.Amount, parsed[i].Amount);
            Assert.Equal(expected.Category, parsed[i].Category);
            Assert.Equal(expected.Description, parsed[i].Description);
            Assert.Equal(expected.Date, parsed[i].Date);
        }
    }

    [Fact]
    public void Write_QuotesFieldsThatNeedIt()
    {
        var ledger = new Ledger();
        ledger.Add(EntryType.Expense, 10m, "market", "a,b", new DateOnly(2026, 12, 1));

        var lines = CsvFile.Write(ledger.Entries).Split('\n');

        Assert.Equal(CsvFile.Header, lines[0]);
        Assert.Equal("1,2026-12-01,gider,10,market,\"a,b\"", lines[1]);
    }

    [Fact]
    public void Read_RejectsUnknownType()
    {
        var ex = Assert.Throws<FormatException>(() => CsvFile.Read("id,tarih,tur,tutar,kategori,aciklama\n1,2026-12-01,borc,10,x,\n"));
        Assert.Contains("borc", ex.Message);
    }

    [Fact]
    public void StoreRoundTrip_KeepsLedgerIntact()
    {
        var path = Path.Combine(Path.GetTempPath(), $"butce-{Guid.NewGuid():N}.json");
        try
        {
            var store = new LedgerStore(path);
            var ledger = new Ledger();
            ledger.Add(EntryType.Expense, 250m, "market", "haftalık alışveriş", new DateOnly(2026, 12, 5));
            ledger.SetBudget("market", 4000m);
            store.Save(ledger);

            var loaded = store.Load();

            Assert.Equal(1, loaded.LastId);
            Assert.Equal("haftalık alışveriş", Assert.Single(loaded.Entries).Description);
            Assert.Equal(4000m, loaded.Budgets["Market"]);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
