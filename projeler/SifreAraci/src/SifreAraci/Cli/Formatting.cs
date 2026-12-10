using System.Globalization;
using SifreAraci.Analysis;

namespace SifreAraci.Cli;

/// <summary>Turkish display text for analysis results.</summary>
public static class Formatting
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static string LevelLabel(StrengthLevel level) => level switch
    {
        StrengthLevel.VeryWeak => "Çok zayıf",
        StrengthLevel.Weak => "Zayıf",
        StrengthLevel.Fair => "Orta",
        StrengthLevel.Strong => "Güçlü",
        _ => "Çok güçlü",
    };

    public static ConsoleColor LevelColor(StrengthLevel level) => level switch
    {
        StrengthLevel.VeryWeak => ConsoleColor.Red,
        StrengthLevel.Weak => ConsoleColor.DarkYellow,
        StrengthLevel.Fair => ConsoleColor.Yellow,
        StrengthLevel.Strong => ConsoleColor.Green,
        _ => ConsoleColor.DarkGreen,
    };

    /// <summary>A five-segment bar such as <c>[###--]</c>.</summary>
    public static string LevelBar(StrengthLevel level)
    {
        int filled = (int)level + 1;
        return "[" + new string('#', filled) + new string('-', 5 - filled) + "]";
    }

    public static string PatternLabel(PatternKind kind) => kind switch
    {
        PatternKind.Repeat => "Tekrar",
        PatternKind.Sequence => "Ardışık dizi",
        PatternKind.KeyboardWalk => "Klavye dizilimi",
        _ => "Yaygın şifre",
    };

    public static string ClassList(CharacterClass classes)
    {
        var names = new List<string>();
        if (classes.HasFlag(CharacterClass.Lowercase)) names.Add("küçük harf");
        if (classes.HasFlag(CharacterClass.Uppercase)) names.Add("büyük harf");
        if (classes.HasFlag(CharacterClass.Digit)) names.Add("rakam");
        if (classes.HasFlag(CharacterClass.Symbol)) names.Add("sembol");
        if (classes.HasFlag(CharacterClass.TurkishLetter)) names.Add("Türkçe harf");
        if (classes.HasFlag(CharacterClass.OtherUnicode)) names.Add("diğer Unicode");
        return names.Count == 0 ? "yok" : string.Join(", ", names);
    }

    /// <summary>Formats an integer with Turkish-style thousands separators (600.000).</summary>
    public static string Number(int value) => value.ToString("#,0", Invariant).Replace(',', '.');

    public static string Bits(double bits) => bits.ToString("0.0", Invariant) + " bit";

    /// <summary>Converts a duration in seconds into a short Turkish phrase.</summary>
    public static string Duration(double seconds)
    {
        if (double.IsNaN(seconds) || seconds < 1)
        {
            return "anında";
        }

        const double minute = 60, hour = 3600, day = 86400, year = 31_557_600;
        (double value, string unit) = seconds switch
        {
            < minute => (seconds, "saniye"),
            < hour => (seconds / minute, "dakika"),
            < day => (seconds / hour, "saat"),
            < year => (seconds / day, "gün"),
            _ => (seconds / year, "yıl"),
        };

        if (unit == "yıl")
        {
            if (value >= 1e12) return "evrenin yaşından çok daha uzun";
            if (value >= 1e6) return $"{(value / 1e6).ToString("0.#", Invariant)} milyon yıl";
            if (value >= 1e3) return $"{(value / 1e3).ToString("0.#", Invariant)} bin yıl";
        }

        return $"{Math.Floor(value).ToString("0", Invariant)} {unit}";
    }
}
