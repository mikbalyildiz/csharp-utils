using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace KodSayaci;

/// <summary>Renders scan results as a plain table, JSON or Markdown.</summary>
public static class ReportFormatter
{
    private static readonly string[] Headers = { "Language", "Files", "Code", "Comment", "Blank", "Total" };

    public static string Table(IReadOnlyList<LanguageStats> stats)
    {
        var rows = ToRows(stats);
        var widths = new int[Headers.Length];
        foreach (var row in rows.Prepend(Headers))
            for (int i = 0; i < row.Length; i++)
                widths[i] = Math.Max(widths[i], row[i].Length);

        var separator = new string('-', widths.Sum() + 2 * (widths.Length - 1));
        var builder = new StringBuilder();

        void WriteRow(string[] row)
        {
            var cells = row.Select((cell, i) => i == 0 ? cell.PadRight(widths[i]) : cell.PadLeft(widths[i]));
            builder.AppendLine(string.Join("  ", cells).TrimEnd());
        }

        builder.AppendLine(separator);
        WriteRow(Headers);
        builder.AppendLine(separator);
        foreach (var row in rows.Take(rows.Count - 1))
            WriteRow(row);
        builder.AppendLine(separator);
        WriteRow(rows[^1]);
        builder.AppendLine(separator);
        return builder.ToString();
    }

    public static string Markdown(IReadOnlyList<LanguageStats> stats)
    {
        var rows = ToRows(stats);
        rows[^1] = rows[^1].Select(cell => $"**{cell}**").ToArray();

        var builder = new StringBuilder();
        builder.AppendLine("| " + string.Join(" | ", Headers) + " |");
        builder.AppendLine("|:---|" + string.Concat(Enumerable.Repeat("---:|", Headers.Length - 1)));
        foreach (var row in rows)
            builder.AppendLine("| " + string.Join(" | ", row) + " |");
        return builder.ToString();
    }

    public static string Json(IReadOnlyList<LanguageStats> stats)
    {
        var total = Sum(stats);
        var document = new
        {
            languages = stats.Select(s => new
            {
                language = s.Language,
                files = s.Files,
                code = s.Lines.Code,
                comment = s.Lines.Comment,
                blank = s.Lines.Blank,
                total = s.Lines.Total,
            }),
            total = new
            {
                files = stats.Sum(s => s.Files),
                code = total.Code,
                comment = total.Comment,
                blank = total.Blank,
                total = total.Total,
            },
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        return JsonSerializer.Serialize(document, options);
    }

    private static LineCounts Sum(IEnumerable<LanguageStats> stats) =>
        stats.Aggregate(default(LineCounts), (sum, s) => sum + s.Lines);

    /// <summary>Builds the body rows followed by a single total row.</summary>
    private static List<string[]> ToRows(IReadOnlyList<LanguageStats> stats)
    {
        static string N(int value) => value.ToString(CultureInfo.InvariantCulture);

        var rows = stats
            .Select(s => new[] { s.Language, N(s.Files), N(s.Lines.Code), N(s.Lines.Comment), N(s.Lines.Blank), N(s.Lines.Total) })
            .ToList();

        var total = Sum(stats);
        rows.Add(new[] { "Total", N(stats.Sum(s => s.Files)), N(total.Code), N(total.Comment), N(total.Blank), N(total.Total) });
        return rows;
    }
}
