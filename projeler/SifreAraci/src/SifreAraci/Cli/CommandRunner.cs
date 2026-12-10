using System.Globalization;
using SifreAraci.Analysis;
using SifreAraci.Generation;
using SifreAraci.Hashing;
using SifreAraci.Resources;

namespace SifreAraci.Cli;

/// <summary>Dispatches parsed commands and renders their results.</summary>
public sealed class CommandRunner
{
    public const int ExitOk = 0;
    public const int ExitUsage = 2;

    private static readonly string[] ValueOptions =
        { "uzunluk", "adet", "kelime-sayisi", "ayirici", "iterasyon", "tuz" };

    private static readonly Dictionary<string, string> Aliases = new()
    {
        ["u"] = "uzunluk",
        ["a"] = "adet",
        ["k"] = "kelime",
        ["n"] = "kelime-sayisi",
        ["i"] = "iterasyon",
    };

    private readonly ConsoleOutput _out;
    private readonly ConsoleOutput _err;
    private readonly Func<string?> _readSecret;

    public CommandRunner(ConsoleOutput output, ConsoleOutput error, Func<string?> readSecret)
    {
        _out = output;
        _err = error;
        _readSecret = readSecret;
    }

    public int Run(string[] args)
    {
        try
        {
            ParsedArguments parsed = new ArgumentParser(ValueOptions, Aliases).Parse(args);
            if (parsed.HasFlag("yardim"))
            {
                PrintHelp();
                return ExitOk;
            }

            return parsed.Command switch
            {
                "uret" or "üret" => Generate(parsed),
                "kontrol" => Check(parsed),
                "hash" => Hash(parsed),
                "yardim" or "yardım" => PrintHelp(),
                _ => throw new UsageException($"Bilinmeyen komut: '{parsed.Command}'. Komutları görmek için 'yardim' yazın."),
            };
        }
        catch (UsageException ex)
        {
            _err.WriteLine("Hata: " + ex.Message, ConsoleColor.Red);
            return ExitUsage;
        }
    }

    private int Generate(ParsedArguments args)
    {
        var generator = new PasswordGenerator(EmbeddedLists.TurkishWords);
        int count = args.GetInt("adet", 1, 1, 100);

        if (args.HasFlag("kelime"))
        {
            var options = new PassphraseOptions
            {
                WordCount = args.GetInt("kelime-sayisi", 6, PassphraseOptions.MinWords, PassphraseOptions.MaxWords),
                Separator = args.GetValue("ayirici") ?? "-",
                Capitalize = args.HasFlag("buyuk"),
                AppendNumber = args.HasFlag("sayi"),
            };

            _out.Heading($"Kelime tabanlı parola ({options.WordCount} kelime, {generator.WordListSize} kelimelik liste)");
            for (int i = 0; i < count; i++)
            {
                _out.WriteLine("  " + generator.GeneratePassphrase(options), ConsoleColor.Green);
            }

            _out.Field("Entropi:", Formatting.Bits(generator.PassphraseEntropy(options)));
            return ExitOk;
        }

        var passwordOptions = new PasswordOptions
        {
            Length = args.GetInt("uzunluk", 16, PasswordOptions.MinLength, PasswordOptions.MaxLength),
            IncludeDigits = !args.HasFlag("rakamsiz"),
            IncludeSymbols = !args.HasFlag("sembolsuz"),
            ExcludeAmbiguous = args.HasFlag("benzer-yok"),
        };

        _out.Heading($"Rastgele şifre ({passwordOptions.Length} karakter)");
        for (int i = 0; i < count; i++)
        {
            _out.WriteLine("  " + generator.Generate(passwordOptions), ConsoleColor.Green);
        }

        _out.Field("Karakter havuzu:", PasswordGenerator.GetCharacterPool(passwordOptions).Length.ToString(CultureInfo.InvariantCulture));
        _out.Field("Entropi:", Formatting.Bits(PasswordGenerator.PasswordEntropy(passwordOptions)));
        return ExitOk;
    }

    private int Check(ParsedArguments args)
    {
        string? password = args.Positionals.Count > 0 ? string.Join(' ', args.Positionals) : _readSecret();
        if (string.IsNullOrEmpty(password))
        {
            throw new UsageException("Kontrol edilecek şifreyi girin: SifreAraci kontrol <şifre>");
        }

        StrengthReport report = new StrengthAnalyzer(EmbeddedLists.CommonPasswords).Analyze(password);
        ConsoleColor levelColor = Formatting.LevelColor(report.Level);

        _out.Heading("Şifre analizi");
        _out.Field("Güç:", $"{Formatting.LevelBar(report.Level)} {Formatting.LevelLabel(report.Level)}", levelColor);
        _out.Field("Uzunluk:", report.Length.ToString(CultureInfo.InvariantCulture));
        _out.Field("Karakter sınıfları:", Formatting.ClassList(report.Classes));
        _out.Field("Havuz büyüklüğü:", report.PoolSize.ToString(CultureInfo.InvariantCulture));
        _out.Field("Ham entropi:", Formatting.Bits(report.RawEntropyBits));
        _out.Field("Etkin entropi:", Formatting.Bits(report.EntropyBits), levelColor);
        _out.Field("Tahmini kırılma:", Formatting.Duration(report.CrackTimeSeconds), levelColor);
        _out.Field("Yaygın şifre:", report.IsCommonPassword ? "EVET" : "hayır",
            report.IsCommonPassword ? ConsoleColor.Red : ConsoleColor.Green);

        if (report.Patterns.Count > 0)
        {
            _out.WriteLine();
            _out.Heading("Bulunan zayıf desenler");
            foreach (PatternMatch match in report.Patterns)
            {
                _out.Write("  - ", ConsoleColor.DarkGray);
                _out.Write($"{Formatting.PatternLabel(match.Kind)}: ", ConsoleColor.Yellow);
                _out.WriteLine($"\"{match.Segment}\" (konum {match.Start + 1})");
            }
        }

        _out.WriteLine();
        _out.Heading("Öneriler");
        foreach (string tip in report.Suggestions)
        {
            _out.WriteLine("  * " + tip);
        }

        _out.WriteLine();
        _out.WriteLine($"Not: Kırılma süresi, saniyede {StrengthAnalyzer.GuessesPerSecond:0e0} tahmin yapan çevrim dışı bir saldırı varsayımıyla hesaplanır.",
            ConsoleColor.DarkGray);
        return ExitOk;
    }

    private int Hash(ParsedArguments args)
    {
        if (args.Positionals.Count == 0)
        {
            throw new UsageException("Özeti alınacak metni girin: SifreAraci hash <metin>");
        }

        string text = string.Join(' ', args.Positionals);
        int iterations = args.GetInt("iterasyon", HashService.DefaultIterations, 1, 10_000_000);
        byte[]? salt = null;
        if (args.GetValue("tuz") is { } saltText)
        {
            try
            {
                salt = Convert.FromBase64String(saltText);
            }
            catch (FormatException)
            {
                throw new UsageException("--tuz değeri Base64 biçiminde olmalı.");
            }
        }

        Pbkdf2Result pbkdf2 = HashService.Pbkdf2(text, salt, iterations);

        _out.Heading("SHA-256");
        _out.WriteLine("  " + HashService.Sha256Hex(text), ConsoleColor.Green);
        _out.WriteLine("  Hızlı, tek yönlü bir özet fonksiyonudur. Aynı girdi her zaman aynı çıktıyı verir;", ConsoleColor.DarkGray);
        _out.WriteLine("  bu yüzden dosya bütünlüğü için uygundur, şifre saklamak için tek başına uygun değildir.", ConsoleColor.DarkGray);
        _out.WriteLine();

        _out.Heading("PBKDF2-HMAC-SHA256");
        _out.Field("Tuz (Base64):", Convert.ToBase64String(pbkdf2.Salt));
        _out.Field("İterasyon:", Formatting.Number(pbkdf2.Iterations));
        _out.Field("Özet (hex):", Convert.ToHexString(pbkdf2.Hash).ToLowerInvariant(), ConsoleColor.Green);
        _out.Field("Saklama biçimi:", pbkdf2.Encoded, ConsoleColor.Green);
        _out.WriteLine("  Rastgele tuz, aynı şifrelerin farklı özetler üretmesini sağlar ve hazır tabloları", ConsoleColor.DarkGray);
        _out.WriteLine("  (rainbow table) işe yaramaz hale getirir. Yüksek iterasyon sayısı her tahmini", ConsoleColor.DarkGray);
        _out.WriteLine("  bilerek yavaşlatır; şifre saklamak için bu yöntemi kullanın.", ConsoleColor.DarkGray);
        return ExitOk;
    }

    private int PrintHelp()
    {
        _out.Heading("SifreAraci - şifre üretme, analiz ve özetleme aracı");
        _out.WriteLine();
        _out.WriteLine("Kullanım:", ConsoleColor.Yellow);
        _out.WriteLine("  SifreAraci <komut> [seçenekler]");
        _out.WriteLine();
        _out.WriteLine("Komutlar:", ConsoleColor.Yellow);
        _out.WriteLine("  uret              Güvenli rastgele şifre veya kelime tabanlı parola üretir");
        _out.WriteLine("  kontrol <şifre>   Şifre gücünü analiz eder (şifre verilmezse gizli olarak sorulur)");
        _out.WriteLine("  hash <metin>      SHA-256 ve PBKDF2 özetlerini açıklamasıyla gösterir");
        _out.WriteLine("  yardim            Bu yardım metnini gösterir");
        _out.WriteLine();
        _out.WriteLine("uret seçenekleri:", ConsoleColor.Yellow);
        _out.WriteLine("  -u, --uzunluk <n>       Şifre uzunluğu (varsayılan 16, 4-256)");
        _out.WriteLine("  -a, --adet <n>          Üretilecek şifre sayısı (varsayılan 1, en fazla 100)");
        _out.WriteLine("      --rakamsiz          Rakam kullanma");
        _out.WriteLine("      --sembolsuz         Sembol kullanma");
        _out.WriteLine("      --benzer-yok        Karışabilen karakterleri çıkar (I l 1 O 0 o ...)");
        _out.WriteLine("  -k, --kelime            Kelime tabanlı parola üret");
        _out.WriteLine("  -n, --kelime-sayisi <n> Kelime sayısı (varsayılan 6, 3-20)");
        _out.WriteLine("      --ayirici <metin>   Kelime ayırıcı (varsayılan '-')");
        _out.WriteLine("      --buyuk             Kelimelerin ilk harfini büyük yap");
        _out.WriteLine("      --sayi              Sona iki basamaklı sayı ekle");
        _out.WriteLine();
        _out.WriteLine("hash seçenekleri:", ConsoleColor.Yellow);
        _out.WriteLine($"  -i, --iterasyon <n>     PBKDF2 iterasyon sayısı (varsayılan {Formatting.Number(HashService.DefaultIterations)})");
        _out.WriteLine("      --tuz <base64>      Rastgele tuz yerine verilen tuzu kullan");
        _out.WriteLine();
        _out.WriteLine("Örnekler:", ConsoleColor.Yellow);
        _out.WriteLine("  SifreAraci uret -u 24 -a 3 --benzer-yok");
        _out.WriteLine("  SifreAraci uret --kelime -n 6 --buyuk --sayi");
        _out.WriteLine("  SifreAraci kontrol \"Qwerty2024!\"");
        _out.WriteLine("  SifreAraci hash merhaba");
        return ExitOk;
    }
}
