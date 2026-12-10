using System.Globalization;

namespace SifreAraci.Cli;

/// <summary>Thrown when the command line cannot be understood.</summary>
public sealed class UsageException : Exception
{
    public UsageException(string message) : base(message) { }
}

/// <summary>The command, positional values and options extracted from the command line.</summary>
public sealed class ParsedArguments
{
    public ParsedArguments(string command, IReadOnlyList<string> positionals,
        IReadOnlyDictionary<string, string> values, IReadOnlySet<string> flags)
    {
        Command = command;
        Positionals = positionals;
        Values = values;
        Flags = flags;
    }

    public string Command { get; }
    public IReadOnlyList<string> Positionals { get; }
    public IReadOnlyDictionary<string, string> Values { get; }
    public IReadOnlySet<string> Flags { get; }

    public bool HasFlag(string name) => Flags.Contains(name);

    public string? GetValue(string name) => Values.TryGetValue(name, out string? value) ? value : null;

    public int GetInt(string name, int fallback, int min, int max)
    {
        string? raw = GetValue(name);
        if (raw is null)
        {
            return fallback;
        }

        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            throw new UsageException($"--{name} için geçerli bir sayı girin (verilen: '{raw}').");
        }

        if (value < min || value > max)
        {
            throw new UsageException($"--{name} değeri {min} ile {max} arasında olmalı (verilen: {value}).");
        }

        return value;
    }
}
