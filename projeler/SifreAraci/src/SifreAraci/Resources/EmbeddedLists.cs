using System.Reflection;

namespace SifreAraci.Resources;

/// <summary>
/// Loads the word lists that are embedded into the assembly at build time.
/// Lists are read once and cached for the lifetime of the process.
/// </summary>
public static class EmbeddedLists
{
    private static readonly Lazy<IReadOnlyList<string>> Words =
        new(() => Load("SifreAraci.Resources.kelimeler.txt"));

    private static readonly Lazy<IReadOnlyList<string>> CommonPasswordList =
        new(() => Load("SifreAraci.Resources.yaygin-sifreler.txt"));

    private static readonly Lazy<HashSet<string>> CommonPasswordSet =
        new(() => new HashSet<string>(CommonPasswordList.Value, StringComparer.OrdinalIgnoreCase));

    /// <summary>Common Turkish words used for passphrase generation.</summary>
    public static IReadOnlyList<string> TurkishWords => Words.Value;

    /// <summary>Frequently used passwords, ordered roughly by popularity.</summary>
    public static IReadOnlyList<string> CommonPasswords => CommonPasswordList.Value;

    /// <summary>Returns true when the value appears in the common password list (case-insensitive).</summary>
    public static bool IsCommonPassword(string value) => CommonPasswordSet.Value.Contains(value);

    private static IReadOnlyList<string> Load(string resourceName)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' was not found.");
        using var reader = new StreamReader(stream);

        var items = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            string trimmed = line.Trim();
            if (trimmed.Length > 0 && !trimmed.StartsWith('#') && seen.Add(trimmed))
            {
                items.Add(trimmed);
            }
        }

        return items.AsReadOnly();
    }
}
