namespace Butce.Cli;

/// <summary>
/// Splits raw arguments into positional values and "--name value" options.
/// Options may appear anywhere; a lone flag without a value is stored as an empty string.
/// </summary>
public sealed class ParsedArgs
{
    private readonly Dictionary<string, string> _options = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> Positionals { get; }

    private ParsedArgs(List<string> positionals) => Positionals = positionals;

    public static ParsedArgs Parse(IEnumerable<string> args)
    {
        var list = args.ToList();
        var positionals = new List<string>();
        var parsed = new ParsedArgs(positionals);

        for (var i = 0; i < list.Count; i++)
        {
            var token = list[i];
            if (token.StartsWith("--", StringComparison.Ordinal) && token.Length > 2)
            {
                var name = token[2..];
                var eq = name.IndexOf('=');
                if (eq >= 0)
                {
                    parsed._options[name[..eq]] = name[(eq + 1)..];
                }
                else if (i + 1 < list.Count && !list[i + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    parsed._options[name] = list[++i];
                }
                else
                {
                    parsed._options[name] = string.Empty;
                }
            }
            else
            {
                positionals.Add(token);
            }
        }
        return parsed;
    }

    public string? Command => Positionals.Count > 0 ? Positionals[0].ToLowerInvariant() : null;

    public string? Arg(int index) => index < Positionals.Count ? Positionals[index] : null;

    public string? Option(string name) => _options.TryGetValue(name, out var value) ? value : null;

    public bool Has(string name) => _options.ContainsKey(name);
}
