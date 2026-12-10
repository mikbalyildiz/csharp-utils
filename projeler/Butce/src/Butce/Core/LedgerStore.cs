using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Butce.Core;

/// <summary>Loads and saves the ledger as an indented JSON file.</summary>
public sealed class LedgerStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public LedgerStore(string path) => FilePath = path;

    public string FilePath { get; }

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".butce", "veri.json");

    public Ledger Load()
    {
        if (!File.Exists(FilePath))
        {
            return new Ledger();
        }

        var json = File.ReadAllText(FilePath);
        var ledger = JsonSerializer.Deserialize<Ledger>(json, Options) ?? new Ledger();

        // Rebuild the dictionary so lookups stay case-insensitive after deserialization.
        ledger.Budgets = new Dictionary<string, decimal>(ledger.Budgets, StringComparer.OrdinalIgnoreCase);
        return ledger;
    }

    public void Save(Ledger ledger)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(FilePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Write to a temporary file first so a crash never leaves a half-written ledger.
        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(ledger, Options));
        File.Move(temp, FilePath, overwrite: true);
    }
}
