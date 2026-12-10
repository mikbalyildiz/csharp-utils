using System.Globalization;

namespace LogAnaliz.Cli;

/// <summary>
/// Command line options. Option names are Turkish to match the tool's audience.
/// </summary>
public sealed class Options
{
    public List<string> Files { get; } = new();
    public int Top { get; set; } = 10;
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
    public int? Status { get; set; }
    public bool Json { get; set; }
    public string? HtmlPath { get; set; }
    public int NotFoundThreshold { get; set; } = 10;
    public string? GenerateSamplePath { get; set; }
    public bool ShowHelp { get; set; }

    public const string Usage = """
        Kullanim: LogAnaliz <dosya> [dosya...] [secenekler]

        Secenekler:
          --ilk <N>                 Ilk N sonucu goster (varsayilan 10)
          --tarih-aralik <A>..<B>   Tarih araligi, ornek 2024-05-01..2024-05-02T12:00
          --durum <kod>             Yalnizca bu HTTP durum kodunu analiz et
          --json                    Raporu JSON olarak yazdir
          --html <dosya>            Bagimsiz HTML rapor olustur
          --404-esik <N>            Supheli sayilacak 404 sayisi (varsayilan 10)
          --ornek-uret <dosya>      Ornek access.log uret
          -h, --yardim              Bu yardimi goster
        """;

    public static Options Parse(IReadOnlyList<string> args)
    {
        var options = new Options();
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "-h":
                case "--help":
                case "--yardim":
                    options.ShowHelp = true;
                    break;
                case "--ilk":
                    options.Top = ParsePositive(Next(args, ref i, arg), arg);
                    break;
                case "--tarih-aralik":
                    (options.From, options.To) = ParseRange(Next(args, ref i, arg));
                    break;
                case "--durum":
                    options.Status = ParsePositive(Next(args, ref i, arg), arg);
                    break;
                case "--json":
                    options.Json = true;
                    break;
                case "--html":
                    options.HtmlPath = Next(args, ref i, arg);
                    break;
                case "--404-esik":
                    options.NotFoundThreshold = ParsePositive(Next(args, ref i, arg), arg);
                    break;
                case "--ornek-uret":
                    options.GenerateSamplePath = Next(args, ref i, arg);
                    break;
                default:
                    if (arg.StartsWith("--", StringComparison.Ordinal))
                    {
                        throw new ArgumentException($"Bilinmeyen secenek: {arg}");
                    }
                    options.Files.Add(arg);
                    break;
            }
        }

        return options;
    }

    /// <summary>
    /// Parses "start..end"; either side may be empty for an open range.
    /// A date without a time component as the end bound covers the whole day.
    /// </summary>
    public static (DateTimeOffset? From, DateTimeOffset? To) ParseRange(string text)
    {
        var parts = text.Split("..");
        if (parts.Length != 2)
        {
            throw new ArgumentException($"Gecersiz tarih araligi: {text} (beklenen: BASLANGIC..BITIS)");
        }

        DateTimeOffset? from = string.IsNullOrWhiteSpace(parts[0]) ? null : ParseDate(parts[0]);
        DateTimeOffset? to = null;
        if (!string.IsNullOrWhiteSpace(parts[1]))
        {
            to = ParseDate(parts[1]);
            if (!parts[1].Contains('T') && !parts[1].Contains(' '))
            {
                to = to.Value.AddDays(1).AddTicks(-1);
            }
        }

        if (from > to)
        {
            throw new ArgumentException("Tarih araliginin baslangici bitisinden sonra olamaz.");
        }

        return (from, to);
    }

    private static DateTimeOffset ParseDate(string text)
    {
        // Dates without an explicit offset are treated as UTC for reproducible results.
        if (DateTimeOffset.TryParse(text.Trim(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var value))
        {
            return value;
        }

        throw new ArgumentException($"Gecersiz tarih: {text}");
    }

    private static string Next(IReadOnlyList<string> args, ref int i, string name)
    {
        if (i + 1 >= args.Count)
        {
            throw new ArgumentException($"{name} icin deger eksik.");
        }
        return args[++i];
    }

    private static int ParsePositive(string text, string name)
    {
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value > 0)
        {
            return value;
        }
        throw new ArgumentException($"{name} pozitif bir tam sayi olmali: {text}");
    }
}
