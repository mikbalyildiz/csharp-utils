using System.Globalization;
using System.Text;

namespace Butce.Core;

/// <summary>Minimal RFC 4180 style CSV reader and writer for ledger entries.</summary>
public static class CsvFile
{
    public const string Header = "id,tarih,tur,tutar,kategori,aciklama";

    public static string Write(IEnumerable<Entry> entries)
    {
        var sb = new StringBuilder();
        sb.Append(Header).Append('\n');
        foreach (var e in entries.OrderBy(e => e.Date).ThenBy(e => e.Id))
        {
            sb.Append(e.Id.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(e.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
              .Append(e.Type == EntryType.Income ? "gelir" : "gider").Append(',')
              .Append(e.Amount.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(Quote(e.Category)).Append(',')
              .Append(Quote(e.Description)).Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>Parses CSV text. Ids in the file are ignored; callers assign fresh ones.</summary>
    public static List<Entry> Read(string text)
    {
        var rows = ParseRows(text);
        var result = new List<Entry>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (i == 0 && row.Count > 0 && row[0].Equals("id", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (row.Count == 1 && row[0].Length == 0)
            {
                continue;
            }
            if (row.Count < 6)
            {
                throw new FormatException($"Satır {i + 1}: 6 sütun bekleniyordu, {row.Count} bulundu.");
            }

            var type = row[2].Trim().ToLowerInvariant() switch
            {
                "gelir" => EntryType.Income,
                "gider" => EntryType.Expense,
                var other => throw new FormatException($"Satır {i + 1}: bilinmeyen tür '{other}'."),
            };

            if (!DateOnly.TryParseExact(row[1].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                throw new FormatException($"Satır {i + 1}: geçersiz tarih '{row[1]}'.");
            }
            if (!decimal.TryParse(row[3].Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
            {
                throw new FormatException($"Satır {i + 1}: geçersiz tutar '{row[3]}'.");
            }

            result.Add(new Entry
            {
                Type = type,
                Date = date,
                Amount = amount,
                Category = Ledger.Normalize(row[4]),
                Description = row[5],
            });
        }
        return result;
    }

    private static string Quote(string value) =>
        value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;

    private static List<List<string>> ParseRows(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    field.Append(c);
                }
                continue;
            }

            switch (c)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    row.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    row.Add(field.ToString());
                    field.Clear();
                    rows.Add(row);
                    row = new List<string>();
                    break;
                default:
                    field.Append(c);
                    break;
            }
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row);
        }
        return rows;
    }
}
