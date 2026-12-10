using TopluAdlandir.Core;

namespace TopluAdlandir.Cli;

public sealed class UsageException : Exception
{
    public UsageException(string message) : base(message) { }
}

/// <summary>Turns command-line arguments into <see cref="RenameOptions"/>.</summary>
public static class ArgumentParser
{
    public static RenameOptions Parse(IReadOnlyList<string> args)
    {
        var options = new RenameOptions();
        bool directorySet = false;

        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];
            switch (arg)
            {
                case "--bul": options.Find = Value(args, ref i, arg); break;
                case "--degistir": options.Replace = Value(args, ref i, arg); break;
                case "--regex": options.UseRegex = true; break;
                case "--sablon": options.Template = Value(args, ref i, arg); break;
                case "--filtre": options.Filter = Value(args, ref i, arg); break;
                case "--kucuk": options.Case = CaseMode.Lower; break;
                case "--buyuk": options.Case = CaseMode.Upper; break;
                case "--turkce-temizle": options.CleanTurkish = true; break;
                case "--uygula": options.Apply = true; break;
                default:
                    if (arg.StartsWith("--", StringComparison.Ordinal))
                    {
                        throw new UsageException($"Bilinmeyen seçenek: {arg}");
                    }
                    if (directorySet)
                    {
                        throw new UsageException($"Birden fazla dizin verildi: {arg}");
                    }
                    options.Directory = arg;
                    directorySet = true;
                    break;
            }
        }

        if (options.Find is null && options.Template is null && options.Case == CaseMode.None && !options.CleanTurkish)
        {
            throw new UsageException("En az bir kural gerekli (--bul, --sablon, --kucuk, --buyuk, --turkce-temizle).");
        }

        if (options.UseRegex && options.Find is not null)
        {
            try
            {
                _ = new System.Text.RegularExpressions.Regex(options.Find);
            }
            catch (ArgumentException ex)
            {
                throw new UsageException($"Geçersiz düzenli ifade: {ex.Message}");
            }
        }

        return options;
    }

    private static string Value(IReadOnlyList<string> args, ref int i, string name)
    {
        if (i + 1 >= args.Count)
        {
            throw new UsageException($"{name} bir değer bekliyor.");
        }
        return args[++i];
    }
}
