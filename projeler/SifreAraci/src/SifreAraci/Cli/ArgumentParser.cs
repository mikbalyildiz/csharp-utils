namespace SifreAraci.Cli;

/// <summary>
/// A small hand-written command line parser.
/// Supported forms: <c>--name value</c>, <c>--name=value</c>, <c>-x value</c>,
/// boolean flags (<c>--flag</c>) and <c>--</c> to end option parsing.
/// </summary>
public sealed class ArgumentParser
{
    private readonly IReadOnlyDictionary<string, string> _aliases;
    private readonly IReadOnlySet<string> _valueOptions;

    /// <param name="valueOptions">Long option names that expect a value.</param>
    /// <param name="aliases">Short alias (without dash) to long option name.</param>
    public ArgumentParser(IEnumerable<string> valueOptions, IReadOnlyDictionary<string, string> aliases)
    {
        _valueOptions = new HashSet<string>(valueOptions, StringComparer.Ordinal);
        _aliases = aliases;
    }

    public ParsedArguments Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0)
        {
            return new ParsedArguments("yardim", Array.Empty<string>(),
                new Dictionary<string, string>(), new HashSet<string>());
        }

        string command = args[0].ToLowerInvariant();
        if (command is "-h" or "--help" or "--yardim" or "help")
        {
            command = "yardim";
        }

        var positionals = new List<string>();
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var flags = new HashSet<string>(StringComparer.Ordinal);
        bool optionsEnded = false;

        for (int i = 1; i < args.Count; i++)
        {
            string arg = args[i];

            if (optionsEnded || arg.Length < 2 || arg[0] != '-' || IsNegativeNumber(arg))
            {
                positionals.Add(arg);
                continue;
            }

            if (arg == "--")
            {
                optionsEnded = true;
                continue;
            }

            string name;
            string? inlineValue = null;
            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                name = arg[2..];
                int eq = name.IndexOf('=');
                if (eq >= 0)
                {
                    inlineValue = name[(eq + 1)..];
                    name = name[..eq];
                }
            }
            else
            {
                string alias = arg[1..];
                if (!_aliases.TryGetValue(alias, out string? longName))
                {
                    throw new UsageException($"Bilinmeyen seçenek: {arg}");
                }

                name = longName;
            }

            if (name is "help" or "yardim" || name == "h")
            {
                flags.Add("yardim");
                continue;
            }

            if (_valueOptions.Contains(name))
            {
                string? value = inlineValue;
                if (value is null)
                {
                    if (i + 1 >= args.Count)
                    {
                        throw new UsageException($"--{name} seçeneği bir değer bekliyor.");
                    }

                    value = args[++i];
                }

                values[name] = value;
            }
            else
            {
                if (inlineValue is not null)
                {
                    throw new UsageException($"--{name} seçeneği değer almaz.");
                }

                flags.Add(name);
            }
        }

        return new ParsedArguments(command, positionals, values, flags);
    }

    private static bool IsNegativeNumber(string arg) => arg.Length > 1 && arg[0] == '-' && char.IsDigit(arg[1]);
}
