using TopluAdlandir.Core;

namespace TopluAdlandir.Cli;

/// <summary>
/// Entry point logic, separated from Main so tests can drive it with a TextWriter.
/// Exit codes: 0 success, 1 conflicts or nothing to undo, 2 usage error.
/// </summary>
public static class App
{
    public const string HelpText = """
        TopluAdlandir - toplu dosya yeniden adlandırma aracı

        Kullanım:
          TopluAdlandir [dizin] [kurallar] [--filtre *.jpg] [--uygula]
          TopluAdlandir geri-al [dizin]
          TopluAdlandir yardim

        Kurallar (bu sırayla uygulanır):
          --bul <metin> --degistir <metin>   Metin bul ve değiştir
          --regex                            --bul değerini düzenli ifade say ($1, ${ad} grupları)
          --sablon <şablon>                  Örn. "tatil_{n:000}{ext}"
                                             Jetonlar: {ad} {ext} {n[:biçim]} {tarih[:biçim]}
          --kucuk / --buyuk                  Türkçe kurallarla küçük/büyük harf (I→ı, i→İ)
          --turkce-temizle                   ç→c ğ→g ı→i ö→o ş→s ü→u, boşluk→-

        Diğer:
          --filtre <desen>                   Yalnızca eşleşen dosyalar (varsayılan *)
          --uygula                           Önizleme yerine dosyaları gerçekten adlandır

        Varsayılan davranış önizlemedir; --uygula verilmedikçe hiçbir dosya değişmez.
        """;

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            if (args.Length == 0 || args[0] is "yardim" or "--yardim" or "-h" or "--help")
            {
                output.WriteLine(HelpText);
                return args.Length == 0 ? 2 : 0;
            }

            if (args[0] == "geri-al")
            {
                return Undo(args.Length > 1 ? args[1] : ".", output, error);
            }

            var options = ArgumentParser.Parse(args);
            var plan = RenamePlanner.Build(options);
            PrintTable(plan, output);

            if (plan.HasConflicts)
            {
                error.WriteLine("Çakışmalar var; hiçbir dosya değiştirilmedi.");
                return 1;
            }

            if (!options.Apply)
            {
                output.WriteLine("Önizleme. Uygulamak için --uygula ekleyin.");
                return 0;
            }

            int count = RenameExecutor.Execute(plan);
            if (count > 0)
            {
                UndoLog.Write(plan);
            }
            output.WriteLine($"{count} dosya yeniden adlandırıldı. Geri almak için: geri-al");
            return 0;
        }
        catch (UsageException ex)
        {
            error.WriteLine($"Hata: {ex.Message}");
            error.WriteLine("Yardım için: TopluAdlandir yardim");
            return 2;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            error.WriteLine($"Hata: {ex.Message}");
            return 1;
        }
    }

    private static int Undo(string directory, TextWriter output, TextWriter error)
    {
        var plan = UndoLog.LoadReversePlan(directory);
        if (plan is null)
        {
            error.WriteLine("Geri alınacak işlem bulunamadı.");
            return 1;
        }

        PrintTable(plan, output);
        if (plan.HasConflicts)
        {
            error.WriteLine("Geri alma çakışma nedeniyle durduruldu; hiçbir dosya değiştirilmedi.");
            return 1;
        }

        int count = RenameExecutor.Execute(plan);
        UndoLog.Delete(directory);
        output.WriteLine($"{count} dosya eski adına döndürüldü.");
        return 0;
    }

    public static void PrintTable(RenamePlan plan, TextWriter output)
    {
        const string oldHeader = "ESKİ AD", newHeader = "YENİ AD", stateHeader = "DURUM";
        int oldWidth = Math.Max(oldHeader.Length, plan.Entries.Select(e => e.OldName.Length).DefaultIfEmpty(0).Max());
        int newWidth = Math.Max(newHeader.Length, plan.Entries.Select(e => e.NewName.Length).DefaultIfEmpty(0).Max());

        output.WriteLine($"{oldHeader.PadRight(oldWidth)}  {newHeader.PadRight(newWidth)}  {stateHeader}");
        output.WriteLine($"{new string('-', oldWidth)}  {new string('-', newWidth)}  {new string('-', 5)}");

        foreach (var entry in plan.Entries)
        {
            string state = entry.Status switch
            {
                EntryStatus.Unchanged => "aynı",
                EntryStatus.Rename => entry.InCycle ? "değişecek (döngü)" : "değişecek",
                _ => $"ÇAKIŞMA: {entry.Note}"
            };
            output.WriteLine($"{entry.OldName.PadRight(oldWidth)}  {entry.NewName.PadRight(newWidth)}  {state}");
        }

        int moves = plan.Moves.Count();
        int conflicts = plan.Entries.Count(e => e.Status == EntryStatus.Conflict);
        output.WriteLine($"Toplam: {plan.Entries.Count} dosya, {moves} değişecek, {conflicts} çakışma.");
    }
}
