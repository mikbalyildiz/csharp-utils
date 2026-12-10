namespace Yedekle;

/// <summary>Parses the command line and dispatches to the commands.</summary>
public static class Cli
{
    public const string Usage = """
        Yedekle - artımlı yedekleme aracı

        Kullanım:
          yedekle <kaynak> <hedef> [--hash] [--zip] [--haric "desen;desen"] [--kuru]
          yedekle liste <hedef>
          yedekle geri-yukle <hedef> <yedek> <klasor> [--kuru]
          yedekle temizle <hedef> --sakla <N> [--kuru]
          yedekle yardim

        Seçenekler:
          --hash          Değişiklikleri boyut+tarih yerine SHA-256 ile tespit et
          --zip           Her yedeği tek bir yedek.zip dosyasına yaz
          --haric <d>     Hariç tutulacak desenler, ';' ile ayrılmış (ör. "*.tmp;node_modules;bin;obj")
                          Kaynaktaki .yedekignore dosyası da okunur (satır başına bir desen)
          --sakla <N>     temizle: en yeni N yedeği tut, gerisini sil
          --kuru          Kuru çalışma: ne yapılacağını göster, hiçbir şey yazma
        """;

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            var parsed = ParsedArgs.Parse(args);
            var command = parsed.Positional.FirstOrDefault();

            switch (command)
            {
                case null or "yardim" or "help" or "-h" or "--help" or "/?":
                    output.WriteLine(Usage);
                    return command is null ? 1 : 0;

                case "liste":
                    return List(parsed.Require(1, "hedef"), output);

                case "geri-yukle":
                {
                    var store = new SnapshotStore(parsed.Require(1, "hedef"));
                    var (files, bytes) = Restorer.Restore(store, parsed.Require(2, "yedek"), parsed.Require(3, "klasor"), parsed.DryRun, output);
                    output.WriteLine();
                    output.WriteLine($"{files} dosya, {Format.Bytes(bytes)} geri yüklendi{(parsed.DryRun ? " (kuru)" : "")}.");
                    return 0;
                }

                case "temizle":
                {
                    if (parsed.Keep is null)
                    {
                        throw new ArgumentException("temizle için --sakla <N> gerekli.");
                    }
                    Retention.Prune(new SnapshotStore(parsed.Require(1, "hedef")), parsed.Keep.Value, parsed.DryRun, output);
                    return 0;
                }

                default:
                {
                    var options = new BackupOptions
                    {
                        Source = parsed.Require(0, "kaynak"),
                        Target = parsed.Require(1, "hedef"),
                        HashMode = parsed.Hash,
                        Zip = parsed.Zip,
                        DryRun = parsed.DryRun,
                        Excludes = parsed.Excludes,
                    };
                    new BackupEngine(output).Run(options);
                    return 0;
                }
            }
        }
        catch (Exception e) when (e is ArgumentException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            error.WriteLine($"Hata: {e.Message}");
            return 2;
        }
    }

    private static int List(string target, TextWriter output)
    {
        var snapshots = new SnapshotStore(target).List();
        if (snapshots.Count == 0)
        {
            output.WriteLine("Hiç yedek yok.");
            return 0;
        }

        output.WriteLine($"{"Yedek",-20} {"Tür",-6} {"Dosya",7} {"Toplam",10} {"Yeni",10}");
        foreach (var m in snapshots)
        {
            output.WriteLine($"{m.Name,-20} {(m.Zip ? "zip" : "klasör"),-6} {m.Files.Count,7} {Format.Bytes(m.TotalBytes),10} {Format.Bytes(m.CopiedBytes),10}");
        }
        output.WriteLine($"{snapshots.Count} yedek.");
        return 0;
    }

    private sealed class ParsedArgs
    {
        public List<string> Positional { get; } = new();
        public List<string> Excludes { get; } = new();
        public bool Hash { get; private set; }
        public bool Zip { get; private set; }
        public bool DryRun { get; private set; }
        public int? Keep { get; private set; }

        public string Require(int index, string name) =>
            index < Positional.Count ? Positional[index] : throw new ArgumentException($"Eksik argüman: <{name}>. 'yedekle yardim' ile kullanımı görün.");

        public static ParsedArgs Parse(string[] args)
        {
            var result = new ParsedArgs();
            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                string NextValue() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{arg} bir değer bekliyor.");

                switch (arg)
                {
                    case "--hash": result.Hash = true; break;
                    case "--zip": result.Zip = true; break;
                    case "--kuru": result.DryRun = true; break;
                    case "--haric": result.Excludes.AddRange(ExcludeMatcher.Split(NextValue())); break;
                    case "--sakla":
                        result.Keep = int.TryParse(NextValue(), out var n) && n > 0
                            ? n
                            : throw new ArgumentException("--sakla pozitif bir sayı bekliyor.");
                        break;
                    default:
                        if (arg.StartsWith("--", StringComparison.Ordinal))
                        {
                            throw new ArgumentException($"Bilinmeyen seçenek: {arg}");
                        }
                        result.Positional.Add(arg);
                        break;
                }
            }
            return result;
        }
    }
}
