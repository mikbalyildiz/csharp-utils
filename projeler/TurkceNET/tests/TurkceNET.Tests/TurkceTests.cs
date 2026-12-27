using Xunit;

namespace TurkceNET.Tests;

public class TurkceTests
{
    [Theory]
    [InlineData("istanbul", "İSTANBUL")]
    [InlineData("ılıca", "ILICA")]
    [InlineData("çağrı şükür öğün", "ÇAĞRI ŞÜKÜR ÖĞÜN")]
    [InlineData("Hello World 123", "HELLO WORLD 123")]
    [InlineData("", "")]
    public void BuyukHarf(string girdi, string beklenen) => Assert.Equal(beklenen, Turkce.BuyukHarf(girdi));

    [Theory]
    [InlineData("İSTANBUL", "istanbul")]
    [InlineData("ISPARTA", "ısparta")]
    [InlineData("IĞDIR", "ığdır")]
    [InlineData("I\u0307zmir", "izmir")] // ayrı yazılmış İ (decomposed İ)
    public void KucukHarf(string girdi, string beklenen) => Assert.Equal(beklenen, Turkce.KucukHarf(girdi));

    [Theory]
    [InlineData("ışık İZMİR", "Işık İzmir")]
    [InlineData("ANKARA'DA KAR VAR", "Ankara'da Kar Var")]
    [InlineData("istiklal cad. no:5", "İstiklal Cad. No:5")]
    [InlineData("  çift  boşluk ", "  Çift  Boşluk ")]
    [InlineData("3üncü kat", "3üncü Kat")]
    public void BasHarfBuyuk(string girdi, string beklenen) => Assert.Equal(beklenen, Turkce.BasHarfBuyuk(girdi));

    [Theory]
    [InlineData("Çağrı Şükür", "Cagri Sukur")]
    [InlineData("IĞDIR İLİ", "IGDIR ILI")]
    [InlineData("kâğıt hâlâ", "kagit hala")]
    [InlineData("naïve", "naïve")]
    public void Ascii(string girdi, string beklenen) => Assert.Equal(beklenen, Turkce.Ascii(girdi));

    [Theory]
    [InlineData("Çağrı'nın İlk Yazısı!", "cagrinin-ilk-yazisi")]
    [InlineData("  --Merhaba,   Dünya--  ", "merhaba-dunya")]
    [InlineData("C# ve .NET 8 ile", "c-ve-net-8-ile")]
    [InlineData("!!!", "")]
    public void Slug(string girdi, string beklenen) => Assert.Equal(beklenen, Turkce.Slug(girdi));

    [Fact]
    public void SlugKelimeOrtasindanKesmez()
    {
        Assert.Equal("turkce-metin", Turkce.Slug("Türkçe metin işlemleri", 15));
        Assert.Equal("cokuzunbirkeli", Turkce.Slug("çokuzunbirkelime", 14));
    }

    [Fact]
    public void Icerir()
    {
        Assert.True(Turkce.Icerir("İSTANBUL BOĞAZI", "istanbul"));
        Assert.False(Turkce.Icerir("ISPARTA", "isparta"));
        Assert.True(Turkce.Icerir("ISPARTA", "ısparta"));
        Assert.False(Turkce.Icerir("Şehir merkezi", "sehir"));
        Assert.True(Turkce.Icerir("Şehir merkezi", "sehir", aksanSiz: true));
        Assert.True(Turkce.Icerir("ISPARTA", "isparta", aksanSiz: true));
    }

    [Fact]
    public void Esit()
    {
        Assert.True(Turkce.Esit("DİYARBAKIR", "diyarbakır"));
        Assert.False(Turkce.Esit("DIYARBAKIR", "diyarbakır"));
        Assert.True(Turkce.Esit("DIYARBAKIR", "diyarbakır", aksanSiz: true));
        Assert.True(Turkce.Esit(null, null));
        Assert.False(Turkce.Esit(null, ""));
    }
}
