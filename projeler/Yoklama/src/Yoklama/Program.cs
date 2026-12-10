using System.Globalization;
using System.Text;
using Yoklama;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

try
{
    return Uygulama.Calistir(args);
}
catch (Exception ex) when (ex is FormatException or ArgumentException or IOException or HataliKomut)
{
    Renk.Hata(ex.Message);
    return 1;
}

/// <summary>Raised for user errors; reported without a stack trace.</summary>
sealed class HataliKomut(string mesaj) : Exception(mesaj);

static class Uygulama
{
    public static int Calistir(string[] args)
    {
        var a = Argumanlar.Ayristir(args);
        string yol = a.Secenek("veri") ?? Depo.VarsayilanYol;

        if (a.Konumsal.Count == 0)
            return Yardim();

        switch (a.Konumsal[0].ToLowerInvariant())
        {
            case "yardim" or "yardım" or "help" or "-h" or "--help":
                return Yardim();
            case "sinif" or "sınıf":
                return SinifKomutu(a, yol);
            case "al":
                return YoklamaAl(a, yol);
            case "rapor":
                return RaporKomutu(a, yol);
            case "disa-aktar" or "dışa-aktar":
                return DisaAktar(a, yol);
            default:
                throw new HataliKomut($"Bilinmeyen komut: '{a.Konumsal[0]}'. 'yardim' yazarak komutları görebilirsiniz.");
        }
    }

    static int SinifKomutu(Argumanlar a, string yol)
    {
        var alt = a.Konumsal.ElementAtOrDefault(1)?.ToLowerInvariant();
        var veri = Depo.Yukle(yol);

        if (alt is "liste" or null)
        {
            if (veri.Siniflar.Count == 0)
                Renk.Uyari("Henüz sınıf yok. Örnek: sinif ekle 12A ornek/ogrenciler.csv");
            foreach (var s in veri.Siniflar)
                Console.WriteLine($"{s.Ad,-8} {s.Ogrenciler.Count,3} öğrenci, {s.Oturumlar.Count,3} ders kaydı");
            return 0;
        }

        if (alt != "ekle")
            throw new HataliKomut("Kullanım: sinif ekle <sınıf> <dosya.csv> | sinif liste");

        string ad = a.Konumsal.ElementAtOrDefault(2) ?? throw new HataliKomut("Sınıf adı eksik.");
        string csv = a.Konumsal.ElementAtOrDefault(3) ?? throw new HataliKomut("CSV dosyası eksik.");
        if (!File.Exists(csv))
            throw new HataliKomut($"Dosya bulunamadı: {csv}");

        var ogrenciler = CsvOkuyucu.DosyadanOku(csv);
        if (ogrenciler.Count == 0)
            throw new HataliKomut("CSV dosyasında öğrenci bulunamadı.");

        var sinif = veri.Bul(ad);
        if (sinif is null)
        {
            sinif = new Sinif { Ad = ad };
            veri.Siniflar.Add(sinif);
        }
        else if (sinif.Oturumlar.Count > 0)
        {
            Renk.Uyari($"{ad} zaten var; öğrenci listesi güncellendi, eski yoklamalar korundu.");
        }
        sinif.Ogrenciler = ogrenciler;

        Depo.Kaydet(veri, yol);
        Renk.Basari($"{ad} sınıfına {ogrenciler.Count} öğrenci eklendi.");
        return 0;
    }

    static int YoklamaAl(Argumanlar a, string yol)
    {
        var veri = Depo.Yukle(yol);
        var sinif = SinifBul(veri, a.Konumsal.ElementAtOrDefault(1));

        var tarih = a.Secenek("tarih") is { } t
            ? DateOnly.ParseExact(t, "yyyy-MM-dd", CultureInfo.InvariantCulture)
            : DateOnly.FromDateTime(DateTime.Today);
        int ders = a.Secenek("ders") is { } d ? int.Parse(d, CultureInfo.InvariantCulture) : 1;

        var durumlar = new Dictionary<int, Durum>();
        bool etkilesimsiz = false;
        foreach (var (anahtar, durum) in new[] { ("yok", Durum.Yok), ("gec", Durum.Gec), ("izinli", Durum.Izinli) })
        {
            if (a.Secenek(anahtar) is not { } liste)
                continue;
            etkilesimsiz = true;
            foreach (var no in Yoklayici.NumaraListesi(liste))
                durumlar[no] = durum;
        }
        if (a.Bayrak("hepsi-var"))
            etkilesimsiz = true;

        if (!etkilesimsiz)
        {
            Renk.Baslik($"{sinif.Ad} · {tarih:dd.MM.yyyy} · {ders}. ders");
            Console.WriteLine("Enter = var, y = yok, g = geç, i = izinli");
            foreach (var ogr in sinif.Ogrenciler)
            {
                while (true)
                {
                    Console.Write($"{ogr.No,4}  {ogr.TamAd,-28} > ");
                    var girdi = Console.ReadLine();
                    if (girdi is null)
                        throw new HataliKomut("Girdi beklenmedik şekilde bitti; yoklama kaydedilmedi.");
                    if (Yoklayici.TusuCevir(girdi) is { } secim)
                    {
                        durumlar[ogr.No] = secim;
                        break;
                    }
                    Renk.Uyari("  Geçersiz tuş. Enter, y, g veya i kullanın.");
                }
            }
        }

        var oturum = Yoklayici.Kaydet(sinif, tarih, ders, durumlar);
        Depo.Kaydet(veri, yol);

        int Say(Durum x) => oturum.Kayitlar.Values.Count(v => v == x);
        Renk.Basari($"Yoklama kaydedildi: {sinif.Ad} {tarih:yyyy-MM-dd} {ders}. ders — " +
                    $"var {Say(Durum.Var)}, yok {Say(Durum.Yok)}, geç {Say(Durum.Gec)}, izinli {Say(Durum.Izinli)}");
        return 0;
    }

    static int RaporKomutu(Argumanlar a, string yol)
    {
        var veri = Depo.Yukle(yol);
        var sinif = SinifBul(veri, a.Konumsal.ElementAtOrDefault(1));
        double sinir = a.Secenek("sinir") is { } s
            ? double.Parse(s.Replace(',', '.'), CultureInfo.InvariantCulture)
            : Rapor.VarsayilanSinir;

        var ozet = Rapor.Hesapla(sinif, sinir);

        if (a.Secenek("html") is { } html)
        {
            File.WriteAllText(html, Rapor.Html(sinif, ozet, sinir), Encoding.UTF8);
            Renk.Basari($"HTML rapor yazıldı: {html}");
            return 0;
        }

        int gun = sinif.Oturumlar.Select(o => o.Tarih).Distinct().Count();
        Renk.Baslik($"{sinif.Ad} devamsızlık raporu · {sinif.Oturumlar.Count} ders, {gun} gün · sınır {Rapor.Sayi(sinir)} gün");
        Console.WriteLine($"{"No",4}  {"Ad Soyad",-26} {"Yok",4} {"Geç",4} {"İzin",4} {"Gün",6} {"%",6}");
        Console.WriteLine(new string('-', 62));
        foreach (var o in ozet)
        {
            var satir = $"{o.Ogrenci.No,4}  {o.Ogrenci.TamAd,-26} {o.YokDers,4} {o.GecDers,4} {o.IzinliDers,4} " +
                        $"{Rapor.Sayi(o.DevamsizGun),6} {o.YuzdeYok.ToString("0.0", CultureInfo.InvariantCulture),6}";
            if (o.SiniriAsti)
                Renk.Yaz(satir + "  ! sınır aşıldı", ConsoleColor.Red);
            else if (o.DevamsizGun > sinir * 0.8)
                Renk.Yaz(satir + "  sınıra yakın", ConsoleColor.Yellow);
            else
                Console.WriteLine(satir);
        }

        int asan = ozet.Count(o => o.SiniriAsti);
        if (asan > 0)
            Renk.Uyari($"{asan} öğrenci devamsızlık sınırını aştı.");
        return 0;
    }

    static int DisaAktar(Argumanlar a, string yol)
    {
        if (!a.Bayrak("csv") && a.Secenek("csv") is null)
            throw new HataliKomut("Şu an yalnızca CSV desteklenir: disa-aktar --csv [dosya.csv]");

        var veri = Depo.Yukle(yol);
        IEnumerable<Sinif> siniflar = a.Secenek("sinif") is { } ad ? [SinifBul(veri, ad)] : veri.Siniflar;
        var csv = Rapor.Csv(siniflar);

        var hedef = a.Secenek("csv") ?? a.Konumsal.ElementAtOrDefault(1);
        if (hedef is null)
        {
            Console.Write(csv);
        }
        else
        {
            File.WriteAllText(hedef, csv, new UTF8Encoding(true)); // BOM keeps Excel happy with Turkish letters
            Renk.Basari($"CSV yazıldı: {hedef}");
        }
        return 0;
    }

    static Sinif SinifBul(Veri veri, string? ad)
    {
        if (string.IsNullOrWhiteSpace(ad))
            throw new HataliKomut("Sınıf adı eksik.");
        return veri.Bul(ad) ?? throw new HataliKomut($"'{ad}' adında bir sınıf yok. Önce: sinif ekle {ad} dosya.csv");
    }

    static int Yardim()
    {
        Renk.Baslik("Yoklama — öğretmenler için yoklama takibi");
        Console.WriteLine("""

        Komutlar:
          sinif ekle <sınıf> <dosya.csv>        Öğrenci listesini içe aktarır
          sinif liste                           Kayıtlı sınıfları gösterir
          al <sınıf> [--tarih YYYY-AA-GG] [--ders N]
                                                Etkileşimli yoklama (Enter=var, y=yok, g=geç, i=izinli)
          al <sınıf> --yok 5,12 [--gec 3] [--izinli 7]
                                                Etkileşimsiz yoklama (diğerleri var sayılır)
          al <sınıf> --hepsi-var                Herkesi var olarak işaretler
          rapor <sınıf> [--sinir 10]            Öğrenci bazında devamsızlık özeti
          rapor <sınıf> --html rapor.html       Yazdırılabilir HTML rapor
          disa-aktar --csv [dosya.csv] [--sinif 12A]
                                                Tüm kayıtları CSV olarak verir
          yardim                                Bu metni gösterir

        Genel seçenekler:
          --veri <dosya.json>                   Veri dosyası (varsayılan: ~/.yoklama/veri.json)

        Renkleri kapatmak için NO_COLOR ortam değişkenini tanımlayın.
        """);
        return 0;
    }
}

/// <summary>Minimal argument parser: positional words plus --key value / --flag options.</summary>
sealed class Argumanlar
{
    public List<string> Konumsal { get; } = new();
    private readonly Dictionary<string, string?> _secenekler = new(StringComparer.OrdinalIgnoreCase);

    public static Argumanlar Ayristir(string[] args)
    {
        var a = new Argumanlar();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].StartsWith("--") && args[i].Length > 2)
            {
                var anahtar = args[i][2..];
                string? deger = null;
                int esit = anahtar.IndexOf('=');
                if (esit > 0)
                {
                    deger = anahtar[(esit + 1)..];
                    anahtar = anahtar[..esit];
                }
                else if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
                {
                    deger = args[++i];
                }
                a._secenekler[Normallestir(anahtar)] = deger;
            }
            else
            {
                a.Konumsal.Add(args[i]);
            }
        }
        return a;
    }

    // Accept both "--sınır" and "--sinir", "--geç" and "--gec".
    private static string Normallestir(string s) =>
        s.Replace('ı', 'i').Replace('ç', 'c').Replace('ş', 's').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o');

    public string? Secenek(string ad) => _secenekler.TryGetValue(ad, out var v) ? v : null;
    public bool Bayrak(string ad) => _secenekler.ContainsKey(ad);
}

static class Renk
{
    private static readonly bool Acik =
        Environment.GetEnvironmentVariable("NO_COLOR") is null && !Console.IsOutputRedirected;

    public static void Yaz(string metin, ConsoleColor renk, TextWriter? hedef = null)
    {
        hedef ??= Console.Out;
        if (!Acik)
        {
            hedef.WriteLine(metin);
            return;
        }
        var onceki = Console.ForegroundColor;
        Console.ForegroundColor = renk;
        hedef.WriteLine(metin);
        Console.ForegroundColor = onceki;
    }

    public static void Baslik(string m) => Yaz(m, ConsoleColor.Cyan);
    public static void Basari(string m) => Yaz(m, ConsoleColor.Green);
    public static void Uyari(string m) => Yaz(m, ConsoleColor.Yellow);
    public static void Hata(string m) => Yaz("Hata: " + m, ConsoleColor.Red, Console.Error);
}
