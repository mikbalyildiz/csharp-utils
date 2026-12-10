using Yoklama;

namespace Yoklama.Tests;

public class CsvOkuyucuTests
{
    [Fact]
    public void Basligi_atlar_ve_uc_sutunu_okur()
    {
        var liste = CsvOkuyucu.Oku(new StringReader("no,ad,soyad\n2,Ayşe,Kaya\n1,Ahmet,Yılmaz\n"));

        Assert.Equal(2, liste.Count);
        Assert.Equal(1, liste[0].No); // sorted by number
        Assert.Equal("Ahmet Yılmaz", liste[0].TamAd);
    }

    [Fact]
    public void Noktali_virgul_ve_tek_sutun_ad_soyad()
    {
        var liste = CsvOkuyucu.Oku(new StringReader("5;Ali Rıza Çelik\n"));

        Assert.Equal("Ali Rıza", liste[0].Ad);
        Assert.Equal("Çelik", liste[0].Soyad);
    }

    [Fact]
    public void Tekrarlanan_numara_hata_verir()
    {
        Assert.Throws<FormatException>(() => CsvOkuyucu.Oku(new StringReader("1,A,B\n1,C,D\n")));
    }

    [Fact]
    public void Ornek_dosya_yirmi_ogrenci_icerir()
    {
        var yol = Path.Combine(AppContext.BaseDirectory, "../../../../../ornek/ogrenciler.csv");
        Assert.Equal(20, CsvOkuyucu.DosyadanOku(yol).Count);
    }
}

public class YoklayiciTests
{
    private static Sinif OrnekSinif(int adet = 3) => new()
    {
        Ad = "12A",
        Ogrenciler = Enumerable.Range(1, adet).Select(i => new Ogrenci { No = i, Ad = "Ö" + i }).ToList()
    };

    [Fact]
    public void Belirtilmeyenler_var_sayilir()
    {
        var s = OrnekSinif();
        var ot = Yoklayici.Kaydet(s, new DateOnly(2026, 12, 10), 2, new Dictionary<int, Durum> { [2] = Durum.Yok });

        Assert.Equal(Durum.Var, ot.Kayitlar[1]);
        Assert.Equal(Durum.Yok, ot.Kayitlar[2]);
        Assert.Equal(Durum.Var, ot.Kayitlar[3]);
    }

    [Fact]
    public void Ayni_tarih_ve_ders_uzerine_yazilir()
    {
        var s = OrnekSinif();
        var t = new DateOnly(2026, 12, 10);
        Yoklayici.Kaydet(s, t, 1, new Dictionary<int, Durum> { [1] = Durum.Yok });
        Yoklayici.Kaydet(s, t, 1, new Dictionary<int, Durum>());

        Assert.Single(s.Oturumlar);
        Assert.Equal(Durum.Var, s.Oturumlar[0].Kayitlar[1]);
    }

    [Fact]
    public void Bilinmeyen_numara_reddedilir()
    {
        Assert.Throws<ArgumentException>(() =>
            Yoklayici.Kaydet(OrnekSinif(), new DateOnly(2026, 1, 1), 1, new Dictionary<int, Durum> { [99] = Durum.Yok }));
    }

    [Theory]
    [InlineData("", Durum.Var)]
    [InlineData("y", Durum.Yok)]
    [InlineData("G", Durum.Gec)]
    [InlineData(" i ", Durum.Izinli)]
    public void Tuslar_dogru_cevrilir(string tus, Durum beklenen) =>
        Assert.Equal(beklenen, Yoklayici.TusuCevir(tus));

    [Fact]
    public void Gecersiz_tus_null_doner() => Assert.Null(Yoklayici.TusuCevir("x"));

    [Fact]
    public void Numara_listesi_ayristirilir() =>
        Assert.Equal(new[] { 5, 12, 17 }, Yoklayici.NumaraListesi("5, 12,17"));
}

public class RaporTests
{
    private static Sinif Sinif2() => new()
    {
        Ad = "12A",
        Ogrenciler = [new Ogrenci { No = 1, Ad = "Ali" }, new Ogrenci { No = 2, Ad = "Veli" }]
    };

    [Fact]
    public void Kismi_gun_kesirli_sayilir()
    {
        var s = Sinif2();
        var t = new DateOnly(2026, 12, 10);
        for (int ders = 1; ders <= 4; ders++)
            Yoklayici.Kaydet(s, t, ders, ders <= 2
                ? new Dictionary<int, Durum> { [1] = Durum.Yok, [2] = Durum.Izinli }
                : new Dictionary<int, Durum> { [2] = Durum.Gec });

        var ozet = Rapor.Hesapla(s);

        Assert.Equal(2, ozet[0].YokDers);
        Assert.Equal(0.5, ozet[0].DevamsizGun);
        Assert.Equal(50.0, ozet[0].YuzdeYok);
        Assert.Equal(0, ozet[1].DevamsizGun); // excused lessons do not count
        Assert.Equal(2, ozet[1].IzinliDers);
        Assert.Equal(2, ozet[1].GecDers);
    }

    [Fact]
    public void Sinir_asilinca_uyari_verilir()
    {
        var s = Sinif2();
        for (int g = 1; g <= 11; g++)
            Yoklayici.Kaydet(s, new DateOnly(2026, 11, g), 1, new Dictionary<int, Durum> { [1] = Durum.Yok });

        var varsayilan = Rapor.Hesapla(s);
        Assert.True(varsayilan[0].SiniriAsti);   // 11 > 10
        Assert.False(varsayilan[1].SiniriAsti);

        Assert.False(Rapor.Hesapla(s, sinir: 11)[0].SiniriAsti); // exactly at the limit is allowed
    }

    [Fact]
    public void Bos_sinifta_yuzde_sifirdir()
    {
        var ozet = Rapor.Hesapla(Sinif2());
        Assert.All(ozet, o => Assert.Equal(0, o.YuzdeYok));
    }

    [Fact]
    public void Html_ve_csv_icerik_uretir()
    {
        var s = Sinif2();
        Yoklayici.Kaydet(s, new DateOnly(2026, 12, 10), 2, new Dictionary<int, Durum> { [2] = Durum.Yok });

        var html = Rapor.Html(s, Rapor.Hesapla(s), 10);
        Assert.Contains("<table>", html);
        Assert.Contains("Veli", html);

        var csv = Rapor.Csv([s]).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, csv.Length);
        Assert.Contains("12A,2026-12-10,2,2,Veli,,yok", csv[2]);
    }
}

public class DepoTests
{
    [Fact]
    public void Kaydet_ve_yukle_ayni_veriyi_verir()
    {
        var yol = Path.Combine(Path.GetTempPath(), $"yoklama-{Guid.NewGuid():N}", "veri.json");
        var veri = new Veri();
        var s = new Sinif { Ad = "9B", Ogrenciler = [new Ogrenci { No = 7, Ad = "Elif", Soyad = "Aydın" }] };
        Yoklayici.Kaydet(s, new DateOnly(2026, 12, 10), 3, new Dictionary<int, Durum> { [7] = Durum.Izinli });
        veri.Siniflar.Add(s);

        Depo.Kaydet(veri, yol);
        var geri = Depo.Yukle(yol);

        Assert.Equal(Durum.Izinli, geri.Bul("9b")!.Oturumlar[0].Kayitlar[7]);
        Directory.Delete(Path.GetDirectoryName(yol)!, true);
    }
}
