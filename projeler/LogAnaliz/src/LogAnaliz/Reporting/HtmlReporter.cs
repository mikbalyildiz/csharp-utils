using System.Net;
using System.Text;
using LogAnaliz.Analysis;

namespace LogAnaliz.Reporting;

/// <summary>
/// Produces a single self-contained HTML file (inline CSS, no external assets).
/// </summary>
public static class HtmlReporter
{
    public static string Render(Report r)
    {
        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html>
            <html lang="tr"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>LogAnaliz raporu</title>
            <style>
            body{font-family:system-ui,-apple-system,Segoe UI,sans-serif;margin:2rem auto;max-width:1000px;color:#1f2933;padding:0 1rem}
            h1{font-size:1.6rem}h2{font-size:1.15rem;margin-top:2rem;border-bottom:1px solid #d9e2ec;padding-bottom:.3rem}
            .cards{display:grid;grid-template-columns:repeat(auto-fit,minmax(170px,1fr));gap:.8rem}
            .card{background:#f5f7fa;border-radius:8px;padding:.8rem 1rem}.card b{display:block;font-size:1.4rem}
            table{border-collapse:collapse;width:100%;font-size:.9rem}td,th{padding:.35rem .5rem;border-bottom:1px solid #e4e7eb;text-align:left;vertical-align:top}
            td.n{text-align:right;width:6rem;font-variant-numeric:tabular-nums}
            .bar{background:#3e7bfa;height:.8rem;border-radius:2px}.warn{color:#b42318}
            code{word-break:break-all}
            </style></head><body>
            """);
        sb.Append($"<h1>LogAnaliz raporu</h1><p>Kaynak: <code>{E(r.Source)}</code></p>");
        sb.Append("<div class=\"cards\">");
        Card(sb, "Toplam istek", r.TotalRequests.ToString());
        Card(sb, "Benzersiz IP", r.UniqueIps.ToString());
        Card(sb, "Aktarilan veri", Format.Bytes(r.TotalBytes));
        Card(sb, "Hatali satir", r.MalformedLines.ToString());
        sb.Append("</div>");

        sb.Append("<h2>Durum kodu siniflari</h2><table>");
        foreach (var (key, count) in r.StatusClasses.Where(c => c.Value > 0))
        {
            BarRow(sb, key, count, r.TotalRequests);
        }
        sb.Append("</table>");

        sb.Append("<h2>Saatlik istek dagilimi</h2><table>");
        var maxHour = Math.Max(1, r.RequestsPerHour.Max());
        for (var h = 0; h < r.RequestsPerHour.Count; h++)
        {
            BarRow(sb, $"{h:00}:00", r.RequestsPerHour[h], maxHour);
        }
        sb.Append("</table>");

        CountTable(sb, "En cok istek yapan IP'ler", r.TopIps);
        CountTable(sb, "En cok istenen yollar", r.TopPaths);
        CountTable(sb, "En yaygin user agent'lar", r.TopUserAgents);

        sb.Append("<h2 class=\"warn\">Supheli aktivite</h2><table><tr><th>IP</th><th>Neden</th><th>Adet</th><th>Ornek</th></tr>");
        foreach (var s in r.Suspicious)
        {
            sb.Append($"<tr><td>{E(s.Ip)}</td><td>{E(s.Reason)}</td><td class=\"n\">{s.Count}</td><td><code>{E(s.Example)}</code></td></tr>");
        }
        sb.Append("</table></body></html>\n");
        return sb.ToString();
    }

    private static void Card(StringBuilder sb, string label, string value) =>
        sb.Append($"<div class=\"card\">{E(label)}<b>{E(value)}</b></div>");

    private static void BarRow(StringBuilder sb, string label, long value, long max)
    {
        var width = max == 0 ? 0 : value * 100.0 / max;
        sb.Append(System.FormattableString.Invariant(
            $"<tr><td style=\"width:6rem\">{E(label)}</td><td><div class=\"bar\" style=\"width:{width:0.#}%\"></div></td><td class=\"n\">{value}</td></tr>"));
    }

    private static void CountTable(StringBuilder sb, string title, IReadOnlyList<CountItem> items)
    {
        sb.Append($"<h2>{E(title)}</h2><table>");
        foreach (var item in items)
        {
            sb.Append($"<tr><td><code>{E(item.Key)}</code></td><td class=\"n\">{item.Count}</td></tr>");
        }
        sb.Append("</table>");
    }

    private static string E(string text) => WebUtility.HtmlEncode(text);
}
