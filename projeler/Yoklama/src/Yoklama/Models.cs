namespace Yoklama;

/// <summary>Attendance status of a single student in a single lesson.</summary>
public enum Durum
{
    Var,
    Yok,
    Gec,
    Izinli
}

public sealed class Ogrenci
{
    public int No { get; set; }
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";

    public string TamAd => $"{Ad} {Soyad}".Trim();
}

/// <summary>One lesson hour on one date, with a status for every student.</summary>
public sealed class Oturum
{
    public DateOnly Tarih { get; set; }
    public int Ders { get; set; } = 1;

    /// <summary>Student number to status. Students missing from the map count as present.</summary>
    public Dictionary<int, Durum> Kayitlar { get; set; } = new();
}

public sealed class Sinif
{
    public string Ad { get; set; } = "";
    public List<Ogrenci> Ogrenciler { get; set; } = new();
    public List<Oturum> Oturumlar { get; set; } = new();
}

/// <summary>Root of the persisted JSON document.</summary>
public sealed class Veri
{
    public int Surum { get; set; } = 1;
    public List<Sinif> Siniflar { get; set; } = new();

    public Sinif? Bul(string ad) =>
        Siniflar.FirstOrDefault(s => string.Equals(s.Ad, ad, StringComparison.OrdinalIgnoreCase));
}
