namespace KitapApi.Models;

/// <summary>A book in the library catalogue.</summary>
public sealed class Kitap
{
    public int Id { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string Yazar { get; set; } = string.Empty;
    public int Yil { get; set; }
    public string? Isbn { get; set; }
}

/// <summary>A registered library member.</summary>
public sealed class Uye
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
}

/// <summary>A single loan of a book to a member.</summary>
public sealed class Odunc
{
    public int Id { get; set; }
    public int KitapId { get; set; }
    public int UyeId { get; set; }
    public DateTimeOffset OduncTarihi { get; set; }
    public DateTimeOffset SonTeslimTarihi { get; set; }
    public DateTimeOffset? IadeTarihi { get; set; }
    public decimal GecikmeUcreti { get; set; }

    public bool Aktif => IadeTarihi is null;
}

/// <summary>Request payload for creating or updating a book.</summary>
public sealed record KitapIstek(string? Baslik, string? Yazar, int Yil, string? Isbn);

/// <summary>Request payload for creating or updating a member.</summary>
public sealed record UyeIstek(string? AdSoyad, string? Eposta);

/// <summary>Request payload for borrowing a book.</summary>
public sealed record OduncIstek(int KitapId, int UyeId);
