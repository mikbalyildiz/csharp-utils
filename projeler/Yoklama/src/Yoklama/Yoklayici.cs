namespace Yoklama;

/// <summary>Records attendance sessions on a class.</summary>
public static class Yoklayici
{
    /// <summary>
    /// Stores a session. An existing session with the same date and lesson is replaced,
    /// so taking attendance twice simply corrects the earlier record.
    /// </summary>
    public static Oturum Kaydet(Sinif sinif, DateOnly tarih, int ders, IReadOnlyDictionary<int, Durum> durumlar)
    {
        if (ders < 1)
            throw new ArgumentOutOfRangeException(nameof(ders), "Ders saati 1 veya daha büyük olmalı.");

        var numaralar = sinif.Ogrenciler.Select(o => o.No).ToHashSet();
        var bilinmeyen = durumlar.Keys.Where(n => !numaralar.Contains(n)).ToList();
        if (bilinmeyen.Count > 0)
            throw new ArgumentException($"Sınıfta olmayan numara: {string.Join(", ", bilinmeyen)}");

        var oturum = new Oturum { Tarih = tarih, Ders = ders };
        foreach (var o in sinif.Ogrenciler)
            oturum.Kayitlar[o.No] = durumlar.TryGetValue(o.No, out var d) ? d : Durum.Var;

        sinif.Oturumlar.RemoveAll(x => x.Tarih == tarih && x.Ders == ders);
        sinif.Oturumlar.Add(oturum);
        sinif.Oturumlar.Sort((a, b) => a.Tarih != b.Tarih ? a.Tarih.CompareTo(b.Tarih) : a.Ders.CompareTo(b.Ders));
        return oturum;
    }

    /// <summary>Parses a list like "5,12,17" into student numbers.</summary>
    public static List<int> NumaraListesi(string metin) =>
        metin.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
             .Select(p => int.TryParse(p, out var n) ? n : throw new FormatException($"Geçersiz numara: '{p}'"))
             .ToList();

    /// <summary>Maps an interactive key to a status. Empty input means present.</summary>
    public static Durum? TusuCevir(string? girdi) => (girdi ?? "").Trim().ToLowerInvariant() switch
    {
        "" or "v" => Durum.Var,
        "y" => Durum.Yok,
        "g" => Durum.Gec,
        "i" => Durum.Izinli,
        _ => null
    };
}
