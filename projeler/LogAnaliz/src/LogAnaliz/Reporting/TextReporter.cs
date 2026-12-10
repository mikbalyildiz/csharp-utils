using System.Text;
using LogAnaliz.Analysis;

namespace LogAnaliz.Reporting;

/// <summary>
/// Renders a human-readable console report.
/// </summary>
public static class TextReporter
{
    private const int BarWidth = 40;

    public static string Render(Report r)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"== LogAnaliz raporu: {r.Source} ==");
        sb.AppendLine($"Toplam istek      : {r.TotalRequests}");
        sb.AppendLine($"Benzersiz IP      : {r.UniqueIps}");
        sb.AppendLine($"Aktarilan veri    : {Format.Bytes(r.TotalBytes)}");
        sb.AppendLine($"Hatali satir      : {r.MalformedLines} / {r.TotalLines}");
        if (r.FirstRequest is { } first && r.LastRequest is { } last)
        {
            sb.AppendLine($"Zaman araligi     : {first:yyyy-MM-dd HH:mm:ss zzz} - {last:yyyy-MM-dd HH:mm:ss zzz}");
        }

        Section(sb, "Durum kodu siniflari");
        foreach (var (key, count) in r.StatusClasses.Where(c => c.Value > 0))
        {
            sb.AppendLine($"  {key,-6} {count,8}  {Percent(count, r.TotalRequests),6}");
        }
        sb.AppendLine("  Kodlar: " + string.Join(", ", r.StatusCodes.Select(s => $"{s.Key}={s.Count}")));

        Table(sb, "En cok istek yapan IP'ler", r.TopIps, 40);
        Table(sb, "En cok istenen yollar", r.TopPaths, 60);
        Table(sb, "En yaygin user agent'lar", r.TopUserAgents, 70);

        Section(sb, "Saatlik istek dagilimi");
        var max = Math.Max(1, r.RequestsPerHour.Max());
        for (var hour = 0; hour < r.RequestsPerHour.Count; hour++)
        {
            var count = r.RequestsPerHour[hour];
            var bar = new string('#', (int)Math.Round((double)count / max * BarWidth));
            sb.AppendLine($"  {hour:00}:00 | {bar,-BarWidth} {count}");
        }

        Section(sb, "Supheli aktivite");
        if (r.Suspicious.Count == 0)
        {
            sb.AppendLine("  Bulunamadi.");
        }
        foreach (var s in r.Suspicious)
        {
            sb.AppendLine($"  {s.Ip,-16} {s.Reason,-26} x{s.Count,-5} {Format.Truncate(s.Example, 60)}");
        }

        return sb.ToString();
    }

    private static void Section(StringBuilder sb, string title)
    {
        sb.AppendLine();
        sb.AppendLine($"-- {title} --");
    }

    private static void Table(StringBuilder sb, string title, IReadOnlyList<CountItem> items, int width)
    {
        Section(sb, title);
        foreach (var item in items)
        {
            sb.AppendLine($"  {item.Count,8}  {Format.Truncate(item.Key, width)}");
        }
    }

    private static string Percent(long part, long total) =>
        total == 0 ? "0%" : $"{part * 100.0 / total:0.0}%";
}
