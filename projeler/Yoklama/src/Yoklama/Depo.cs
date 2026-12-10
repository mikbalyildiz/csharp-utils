using System.Text.Json;
using System.Text.Json.Serialization;

namespace Yoklama;

/// <summary>Loads and saves the JSON data file.</summary>
public static class Depo
{
    private static readonly JsonSerializerOptions Secenekler = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string VarsayilanYol =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".yoklama", "veri.json");

    public static Veri Yukle(string yol)
    {
        if (!File.Exists(yol))
            return new Veri();
        var json = File.ReadAllText(yol);
        return JsonSerializer.Deserialize<Veri>(json, Secenekler) ?? new Veri();
    }

    public static void Kaydet(Veri veri, string yol)
    {
        var klasor = Path.GetDirectoryName(Path.GetFullPath(yol));
        if (!string.IsNullOrEmpty(klasor))
            Directory.CreateDirectory(klasor);

        // Write to a temp file first so a crash never leaves a half-written file behind.
        var gecici = yol + ".tmp";
        File.WriteAllText(gecici, JsonSerializer.Serialize(veri, Secenekler));
        File.Move(gecici, yol, overwrite: true);
    }
}
