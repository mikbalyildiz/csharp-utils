namespace CSharp.Validation.Turkey;

/// <summary>Türkiye'nin 81 ili, plaka koduna göre sıralı.</summary>
public static class City
{
    private static readonly string[] Names =
    {
        "Adana", "Adıyaman", "Afyonkarahisar", "Ağrı", "Amasya", "Ankara", "Antalya", "Artvin",
        "Aydın", "Balıkesir", "Bilecik", "Bingöl", "Bitlis", "Bolu", "Burdur", "Bursa",
        "Çanakkale", "Çankırı", "Çorum", "Denizli", "Diyarbakır", "Edirne", "Elazığ", "Erzincan",
        "Erzurum", "Eskişehir", "Gaziantep", "Giresun", "Gümüşhane", "Hakkari", "Hatay", "Isparta",
        "Mersin", "İstanbul", "İzmir", "Kars", "Kastamonu", "Kayseri", "Kırklareli", "Kırşehir",
        "Kocaeli", "Konya", "Kütahya", "Malatya", "Manisa", "Kahramanmaraş", "Mardin", "Muğla",
        "Muş", "Nevşehir", "Niğde", "Ordu", "Rize", "Sakarya", "Samsun", "Siirt",
        "Sinop", "Sivas", "Tekirdağ", "Tokat", "Trabzon", "Tunceli", "Şanlıurfa", "Uşak",
        "Van", "Yozgat", "Zonguldak", "Aksaray", "Bayburt", "Karaman", "Kırıkkale", "Batman",
        "Şırnak", "Bartın", "Ardahan", "Iğdır", "Yalova", "Karabük", "Kilis", "Osmaniye",
        "Düzce",
    };

    /// <summary>İl sayısı.</summary>
    public static int Count => Names.Length;

    /// <summary>Bir plaka kodunun (1–81) ili; aralık dışındaysa null.</summary>
    public static string? FromPlateCode(int code) =>
        code is >= 1 and <= 81 ? Names[code - 1] : null;

    /// <summary>Bir il adının plaka kodu (büyük/küçük harf duyarsız, Türkçe kurallar); yoksa null.</summary>
    public static int? ToPlateCode(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var turkish = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        var index = Array.FindIndex(Names, n =>
            string.Compare(n, name.Trim(), turkish, System.Globalization.CompareOptions.IgnoreCase) == 0);
        return index >= 0 ? index + 1 : null;
    }
}
