using System.Net.Mail;
using KitapApi.Models;

namespace KitapApi.Services;

/// <summary>Request validation. Each method returns field errors in the shape expected by ValidationProblem.</summary>
public static class Validation
{
    public static Dictionary<string, string[]> Validate(KitapIstek r)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(r.Baslik)) errors["baslik"] = ["Başlık zorunludur."];
        else if (r.Baslik.Length > 200) errors["baslik"] = ["Başlık en fazla 200 karakter olabilir."];
        if (string.IsNullOrWhiteSpace(r.Yazar)) errors["yazar"] = ["Yazar zorunludur."];
        if (r.Yil < 1000 || r.Yil > DateTime.UtcNow.Year) errors["yil"] = [$"Yıl 1000 ile {DateTime.UtcNow.Year} arasında olmalıdır."];
        return errors;
    }

    public static Dictionary<string, string[]> Validate(UyeIstek r)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(r.AdSoyad)) errors["adSoyad"] = ["Ad soyad zorunludur."];
        if (string.IsNullOrWhiteSpace(r.Eposta) || !IsEmail(r.Eposta)) errors["eposta"] = ["Geçerli bir e-posta adresi giriniz."];
        return errors;
    }

    public static Dictionary<string, string[]> Validate(OduncIstek r)
    {
        var errors = new Dictionary<string, string[]>();
        if (r.KitapId <= 0) errors["kitapId"] = ["Geçerli bir kitap kimliği giriniz."];
        if (r.UyeId <= 0) errors["uyeId"] = ["Geçerli bir üye kimliği giriniz."];
        return errors;
    }

    private static bool IsEmail(string value) =>
        MailAddress.TryCreate(value.Trim(), out var address) && address.Address == value.Trim();
}
