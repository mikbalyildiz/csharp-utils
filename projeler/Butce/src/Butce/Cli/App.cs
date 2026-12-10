using System.Globalization;
using Butce.Core;

namespace Butce.Cli;

/// <summary>Raised for invalid user input; the message is shown to the user as is.</summary>
public sealed class UsageException(string message) : Exception(message);

/// <summary>Dispatches commands against a ledger stored on disk.</summary>
public sealed class App
{
    private readonly Output _out;
    private readonly Func<DateOnly> _today;

    public App(Output output, Func<DateOnly> today)
    {
        _out = output;
        _today = today;
    }

    public int Run(string[] args)
    {
        var parsed = ParsedArgs.Parse(args);
        var store = new LedgerStore(parsed.Option("veri") is { Length: > 0 } path ? path : LedgerStore.DefaultPath);

        try
        {
            switch (parsed.Command)
            {
                case null:
                case "yardim":
                case "yardım":
                case "help":
                    PrintHelp();
                    return 0;
                case "ekle":
                    Add(parsed, store);
                    return 0;
                case "liste":
                    List(parsed, store);
                    return 0;
                case "rapor":
                    Report(parsed, store);
                    return 0;
                case "butce":
                case "bütçe":
                    Budget(parsed, store);
                    return 0;
                case "sil":
                    Delete(parsed, store);
                    return 0;
                case "disa-aktar":
                    Export(parsed, store);
                    return 0;
                case "ice-aktar":
                    Import(parsed, store);
                    return 0;
                default:
                    throw new UsageException($"Bilinmeyen komut: '{parsed.Command}'. Komutlar için 'yardim' yazın.");
            }
        }
        catch (UsageException ex)
        {
            _out.Error("Hata: " + ex.Message);
            return 1;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or System.Text.Json.JsonException)
        {
            _out.Error("Hata: " + ex.Message);
            return 2;
        }
    }

    private void Add(ParsedArgs p, LedgerStore store)
    {
        var type = p.Arg(1)?.ToLowerInvariant() switch
        {
            "gelir" => EntryType.Income,
            "gider" => EntryType.Expense,
            _ => throw new UsageException("Kullanım: ekle <gelir|gider> <tutar> <kategori> [açıklama] [--tarih yyyy-aa-gg]"),
        };
        if (!Money.TryParse(p.Arg(2), out var amount))
        {
            throw new UsageException($"Geçersiz tutar: '{p.Arg(2)}'. Pozitif bir sayı girin (ör. 250 veya 1.234,50).");
        }
        var category = p.Arg(3);
        if (string.IsNullOrWhiteSpace(category))
        {
            throw new UsageException("Kategori belirtilmedi.");
        }
        var description = string.Join(' ', p.Positionals.Skip(4));
        var date = ParseDate(p.Option("tarih"));

        var ledger = store.Load();
        var entry = ledger.Add(type, amount, category, description, date);
        store.Save(ledger);

        var label = type == EntryType.Income ? "Gelir" : "Gider";
        _out.Success($"{label} eklendi (#{entry.Id}): {Money.Format(amount)} · {entry.Category} · {date:yyyy-MM-dd}");

        if (type == EntryType.Expense)
        {
            foreach (var w in ReportBuilder.BudgetWarnings(ledger, YearMonth.From(date)).Where(w => w.Category == entry.Category))
            {
                PrintWarning(w);
            }
        }
    }

    private void List(ParsedArgs p, LedgerStore store)
    {
        var month = ParseMonth(p.Option("ay"));
        var entries = store.Load().InMonth(month).ToList();

        _out.Line($"İşlemler — {month.DisplayName}", ConsoleColor.Cyan);
        if (entries.Count == 0)
        {
            _out.Line("Bu ay için kayıt yok.", ConsoleColor.DarkGray);
            return;
        }

        _out.Line($"{"#",4}  {"Tarih",-10}  {"Tür",-5}  {"Tutar",14}  {"Kategori",-14}  Açıklama", ConsoleColor.DarkGray);
        foreach (var e in entries)
        {
            var isIncome = e.Type == EntryType.Income;
            _out.Write($"{e.Id,4}  {e.Date:yyyy-MM-dd}  {(isIncome ? "gelir" : "gider"),-5}  ");
            _out.Write($"{(isIncome ? "+" : "-") + Money.Format(e.Amount),14}", isIncome ? ConsoleColor.Green : ConsoleColor.Red);
            _out.Line($"  {e.Category,-14}  {e.Description}");
        }
    }

    private void Report(ParsedArgs p, LedgerStore store)
    {
        var month = ParseMonth(p.Option("ay"));
        var report = ReportBuilder.Build(store.Load(), month);

        _out.Line($"Aylık Rapor — {month.DisplayName}", ConsoleColor.Cyan);
        _out.Line(new string('─', 52), ConsoleColor.DarkGray);
        _out.Write("Gelir  : ");
        _out.Line(Money.Format(report.Income), ConsoleColor.Green);
        _out.Write("Gider  : ");
        _out.Line(Money.Format(report.Expense), ConsoleColor.Red);
        _out.Write("Bakiye : ");
        _out.Line(Money.Format(report.Balance), report.Balance >= 0 ? ConsoleColor.Green : ConsoleColor.Red);
        _out.Line();

        if (report.Categories.Count > 0)
        {
            _out.Line("Kategorilere göre giderler", ConsoleColor.Cyan);
            var width = Math.Max(8, report.Categories.Max(c => c.Category.Length));
            foreach (var c in report.Categories)
            {
                _out.Write($"{c.Category.PadRight(width)}  {Money.Format(c.Amount),12}  {Money.Percent(c.Share),6}  ");
                _out.Line(ReportBuilder.Bar(c.Share), ConsoleColor.Magenta);
            }
            _out.Line();
        }

        var previous = month.Previous();
        _out.Line($"Önceki ay ({previous.DisplayName}) ile karşılaştırma", ConsoleColor.Cyan);
        _out.Line($"Gelir  : {Money.Format(report.PreviousIncome),12} → {Money.Format(report.Income),12}  {Change(report.IncomeChange)}");
        _out.Line($"Gider  : {Money.Format(report.PreviousExpense),12} → {Money.Format(report.Expense),12}  {Change(report.ExpenseChange)}");

        if (report.Warnings.Count > 0)
        {
            _out.Line();
            foreach (var w in report.Warnings)
            {
                PrintWarning(w);
            }
        }
    }

    private void Budget(ParsedArgs p, LedgerStore store)
    {
        var ledger = store.Load();
        var action = p.Arg(1)?.ToLowerInvariant();

        if (action == "koy")
        {
            var category = p.Arg(2);
            if (string.IsNullOrWhiteSpace(category) || !Money.TryParse(p.Arg(3), out var limit))
            {
                throw new UsageException("Kullanım: butce koy <kategori> <aylık limit>");
            }
            ledger.SetBudget(category, limit);
            store.Save(ledger);
            _out.Success($"Bütçe ayarlandı: {Ledger.Normalize(category)} için aylık {Money.Format(limit)}");
            return;
        }

        if (action is null or "liste")
        {
            var month = ParseMonth(p.Option("ay"));
            if (ledger.Budgets.Count == 0)
            {
                _out.Line("Tanımlı bütçe yok. Eklemek için: butce koy <kategori> <limit>", ConsoleColor.DarkGray);
                return;
            }
            var spent = ReportBuilder.Build(ledger, month).Categories.ToDictionary(c => c.Category, c => c.Amount);
            _out.Line($"Bütçeler — {month.DisplayName}", ConsoleColor.Cyan);
            foreach (var (category, limit) in ledger.Budgets.OrderBy(b => b.Key, StringComparer.Ordinal))
            {
                var used = spent.GetValueOrDefault(category);
                var ratio = limit == 0 ? 0 : used / limit;
                var color = ratio > 1 ? ConsoleColor.Red : ratio >= 0.8m ? ConsoleColor.Yellow : ConsoleColor.Green;
                _out.Write($"{category,-14} {Money.Format(used),12} / {Money.Format(limit),12}  ");
                _out.Line($"{ReportBuilder.Bar(ratio)} {Money.Percent(ratio)}", color);
            }
            return;
        }

        throw new UsageException("Kullanım: butce koy <kategori> <limit> | butce liste [--ay yyyy-aa]");
    }

    private void Delete(ParsedArgs p, LedgerStore store)
    {
        if (!int.TryParse(p.Arg(1), NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            throw new UsageException("Kullanım: sil <id>");
        }
        var ledger = store.Load();
        if (!ledger.Remove(id))
        {
            throw new UsageException($"#{id} numaralı kayıt bulunamadı.");
        }
        store.Save(ledger);
        _out.Success($"#{id} silindi.");
    }

    private void Export(ParsedArgs p, LedgerStore store)
    {
        var path = p.Option("csv") is { Length: > 0 } option ? option : p.Arg(1);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new UsageException("Kullanım: disa-aktar --csv <dosya.csv>");
        }
        var ledger = store.Load();
        File.WriteAllText(path, CsvFile.Write(ledger.Entries));
        _out.Success($"{ledger.Entries.Count} kayıt '{path}' dosyasına aktarıldı.");
    }

    private void Import(ParsedArgs p, LedgerStore store)
    {
        var path = p.Arg(1) ?? p.Option("csv");
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new UsageException("Kullanım: ice-aktar <dosya.csv>");
        }
        if (!File.Exists(path))
        {
            throw new UsageException($"Dosya bulunamadı: {path}");
        }

        var imported = CsvFile.Read(File.ReadAllText(path));
        var ledger = store.Load();
        foreach (var e in imported)
        {
            ledger.Add(e.Type, e.Amount, e.Category, e.Description, e.Date);
        }
        store.Save(ledger);
        _out.Success($"{imported.Count} kayıt içe aktarıldı.");
    }

    private void PrintWarning(BudgetWarning w) =>
        _out.Warning($"Uyarı: '{w.Category}' bütçesi aşıldı — {Money.Format(w.Spent)} / {Money.Format(w.Limit)} (fazla: {Money.Format(w.Over)})");

    private static string Change(decimal? ratio) => ratio switch
    {
        null => "(karşılaştırma yok)",
        >= 0 => "▲ +" + Money.Percent(ratio.Value),
        _ => "▼ -" + Money.Percent(-ratio.Value),
    };

    private DateOnly ParseDate(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return _today();
        }
        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }
        throw new UsageException($"Geçersiz tarih: '{text}'. Biçim: yyyy-aa-gg");
    }

    private YearMonth ParseMonth(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return YearMonth.From(_today());
        }
        if (YearMonth.TryParse(text, out var month))
        {
            return month;
        }
        throw new UsageException($"Geçersiz ay: '{text}'. Biçim: yyyy-aa");
    }

    private void PrintHelp()
    {
        _out.Line("Butce — komut satırı kişisel bütçe takibi", ConsoleColor.Cyan);
        _out.Line();
        _out.Line("Kullanım: butce <komut> [argümanlar] [--veri <dosya.json>]");
        _out.Line();
        (string Command, string Description)[] rows =
        {
            ("ekle gider <tutar> <kategori> [açıklama] [--tarih yyyy-aa-gg]", "Gider ekler"),
            ("ekle gelir <tutar> <kategori> [açıklama] [--tarih yyyy-aa-gg]", "Gelir ekler"),
            ("liste [--ay yyyy-aa]", "Aylık işlemleri listeler"),
            ("rapor [--ay yyyy-aa]", "Aylık özet, kategori dağılımı ve önceki ay karşılaştırması"),
            ("butce koy <kategori> <limit>", "Kategori için aylık limit belirler"),
            ("butce liste [--ay yyyy-aa]", "Bütçe kullanımını gösterir"),
            ("sil <id>", "Kaydı siler"),
            ("disa-aktar --csv <dosya.csv>", "Tüm kayıtları CSV olarak dışa aktarır"),
            ("ice-aktar <dosya.csv>", "CSV dosyasından kayıt ekler"),
            ("yardim", "Bu yardım metnini gösterir"),
        };
        foreach (var (command, description) in rows)
        {
            _out.Write($"  {command,-66}", ConsoleColor.Yellow);
            _out.Line(description);
        }
        _out.Line();
        _out.Line($"Varsayılan veri dosyası: {LedgerStore.DefaultPath}", ConsoleColor.DarkGray);
    }
}
