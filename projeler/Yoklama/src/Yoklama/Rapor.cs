using System.Globalization;
using System.Net;
using System.Text;

namespace Yoklama;

public sealed record OgrenciOzeti(
    Ogrenci Ogrenci,
    int ToplamDers,
    int YokDers,
    int GecDers,
    int IzinliDers,
    double DevamsizGun,
    double YuzdeYok,
    bool SiniriAsti);

/// <summary>Absence math and report rendering.</summary>
public static class Rapor
{
    public const double VarsayilanSinir = 10;

    /// <summary>
    /// Builds per-student totals. Absence days are counted per date: missing every lesson
    /// recorded on a day is one full day, missing two of four lessons is half a day, and so on.
    /// Excused (izinli) lessons are reported separately and do not count towards the limit.
    /// </summary>
    public static List<OgrenciOzeti> Hesapla(Sinif sinif, double sinir = VarsayilanSinir)
    {
        var gunler = sinif.Oturumlar.GroupBy(o => o.Tarih).ToList();
        int toplamDers = sinif.Oturumlar.Count;

        return sinif.Ogrenciler.Select(ogr =>
        {
            int yok = 0, gec = 0, izinli = 0;
            double gun = 0;

            foreach (var g in gunler)
            {
                int gunYok = 0;
                foreach (var oturum in g)
                {
                    var d = oturum.Kayitlar.TryGetValue(ogr.No, out var x) ? x : Durum.Var;
                    switch (d)
                    {
                        case Durum.Yok: yok++; gunYok++; break;
                        case Durum.Gec: gec++; break;
                        case Durum.Izinli: izinli++; break;
                    }
                }
                gun += (double)gunYok / g.Count();
            }

            gun = Math.Round(gun, 2);
            double yuzde = toplamDers == 0 ? 0 : Math.Round(100.0 * yok / toplamDers, 1);
            return new OgrenciOzeti(ogr, toplamDers, yok, gec, izinli, gun, yuzde, gun > sinir);
        }).ToList();
    }

    public static string Sayi(double d) => d.ToString("0.##", CultureInfo.InvariantCulture);

    public static string Html(Sinif sinif, IReadOnlyList<OgrenciOzeti> ozet, double sinir)
    {
        string E(string s) => WebUtility.HtmlEncode(s);
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"tr\"><head><meta charset=\"utf-8\">");
        sb.AppendLine($"<title>{E(sinif.Ad)} Devamsızlık Raporu</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:Arial,Helvetica,sans-serif;margin:2rem;color:#222}");
        sb.AppendLine("table{border-collapse:collapse;width:100%}th,td{border:1px solid #999;padding:4px 8px;text-align:left}");
        sb.AppendLine("th{background:#eee}td.n{text-align:right}tr.asim td{background:#fde2e2;font-weight:bold}");
        sb.AppendLine("@media print{body{margin:0}button{display:none}}");
        sb.AppendLine("</style></head><body>");
        sb.AppendLine($"<h1>{E(sinif.Ad)} Sınıfı Devamsızlık Raporu</h1>");
        sb.AppendLine($"<p>Kayıtlı ders: {sinif.Oturumlar.Count} · Gün: {sinif.Oturumlar.Select(o => o.Tarih).Distinct().Count()} · Sınır: {Sayi(sinir)} gün · Rapor tarihi: {DateTime.Now:dd.MM.yyyy}</p>");
        sb.AppendLine("<button onclick=\"window.print()\">Yazdır</button>");
        sb.AppendLine("<table><thead><tr><th>No</th><th>Ad Soyad</th><th>Yok (ders)</th><th>Geç</th><th>İzinli</th><th>Devamsız gün</th><th>%</th><th>Durum</th></tr></thead><tbody>");
        foreach (var o in ozet)
        {
            sb.Append(o.SiniriAsti ? "<tr class=\"asim\">" : "<tr>");
            sb.Append($"<td class=\"n\">{o.Ogrenci.No}</td><td>{E(o.Ogrenci.TamAd)}</td>");
            sb.Append($"<td class=\"n\">{o.YokDers}</td><td class=\"n\">{o.GecDers}</td><td class=\"n\">{o.IzinliDers}</td>");
            sb.Append($"<td class=\"n\">{Sayi(o.DevamsizGun)}</td><td class=\"n\">{o.YuzdeYok.ToString("0.0", CultureInfo.InvariantCulture)}</td>");
            sb.AppendLine($"<td>{(o.SiniriAsti ? "SINIR AŞILDI" : "")}</td></tr>");
        }
        sb.AppendLine("</tbody></table></body></html>");
        return sb.ToString();
    }

    /// <summary>Flat export: one row per student per recorded lesson.</summary>
    public static string Csv(IEnumerable<Sinif> siniflar)
    {
        var sb = new StringBuilder();
        sb.AppendLine("sinif,tarih,ders,no,ad,soyad,durum");
        foreach (var s in siniflar)
            foreach (var ot in s.Oturumlar)
                foreach (var ogr in s.Ogrenciler)
                {
                    var d = ot.Kayitlar.TryGetValue(ogr.No, out var x) ? x : Durum.Var;
                    sb.AppendLine(string.Join(',', Alan(s.Ad), ot.Tarih.ToString("yyyy-MM-dd"), ot.Ders,
                        ogr.No, Alan(ogr.Ad), Alan(ogr.Soyad), DurumAdi(d)));
                }
        return sb.ToString();
    }

    public static string DurumAdi(Durum d) => d switch
    {
        Durum.Var => "var",
        Durum.Yok => "yok",
        Durum.Gec => "geç",
        Durum.Izinli => "izinli",
        _ => d.ToString()
    };

    private static string Alan(string s) =>
        s.IndexOfAny([',', '"', '\n']) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}
