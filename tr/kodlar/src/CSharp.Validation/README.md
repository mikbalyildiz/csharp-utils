# CSharp.Validation

[English](../../../../en/code/src/CSharp.Validation/README.md) | **Türkçe**

Türk uygulamalarının gerçekte aldığı veriler için doğrulama: T.C. Kimlik
No, VKN, IBAN, telefon numarası, plaka, posta kodu. Yanında genel amaçlı
kontroller (e-posta, IP, kart numarası, ISBN, şifre gücü) ve bunları bir
araya getiren küçük bir fluent doğrulayıcı. Bağımlılık yok.

## Kurulum

```sh
dotnet add reference ../csharp-utils/src/CSharp.Validation/CSharp.Validation.csproj
```

## Hızlı başlangıç

```csharp
using CSharp.Validation;
using CSharp.Validation.Turkey;

TcKimlik.IsValid("10000000146");                  // true
Iban.IsValidTr("TR33 0006 1005 1978 6457 8413 26"); // true
Phone.NormalizeTr("0532 123 45 67");               // "+905321234567"
Plate.CityOf("25 ABC 123");                        // "Erzurum"
Card.DetectBrand("9792 0300 0000 0000");           // CardBrand.Troy

var report = Password.Check("abcdefgh");
// report.Strength == PasswordStrength.Weak
// report.Problems: "En az bir büyük harf içermeli.", "En az bir rakam içermeli.", ...
```

### Fluent doğrulayıcı

```csharp
using CSharp.Validation.Fluent;

Validator<Student> validator = new Validator<Student>()
    .RuleFor(s => s.Name).NotEmpty().Length(2, 40)
    .RuleFor(s => s.TcNo).Must(TcKimlik.IsValid).WithMessage("Geçersiz T.C. kimlik no.")
    .RuleFor(s => s.Email).Matches(@"@ogr\.edu\.tr$").WithMessage("Okul e-postası gerekli.");

ValidationResult result = validator.Validate(student);
if (!result.IsValid)
    return BadRequest(result.ToDictionary());
```

## Türkiye'ye özel kontroller nasıl çalışır

| Numara | Kural |
| --- | --- |
| T.C. Kimlik No | 11 hane, ilk hane 0 olamaz, iki kontrol hanesi (formül için `TcKimlik.cs`) |
| VKN | 10 hane, son hane GİB kontrol hanesi |
| IBAN | `TR` + 24 hane, ISO 13616 mod-97 sonucu 1 |
| Telefon | 2–5 ya da 850 ile başlayan 10 haneli ulusal numara |
| Plaka | İl kodu 01–81, izin verilen kombinasyonlarda 1–3 harf ve 2–5 rakam |
| Posta kodu | 5 hane, ilk iki hane il kodu |

Kontrol hanesinin tutması numaranın doğru biçimde olduğunu gösterir, birine
ait olduğunu değil. `TcKimlik.GenerateForTest()` yalnızca test verisi için
biçimce geçerli numaralar üretir.

## API

### `CSharp.Validation.Turkey`

| Üye | Açıklama |
| --- | --- |
| `TcKimlik.IsValid` / `TcKimlik.GenerateForTest` | T.C. kimlik numarası |
| `Vkn.IsValid` | Şirket vergi numarası |
| `Iban.IsValid` / `Iban.IsValidTr` / `Iban.Format` | Herhangi bir IBAN, Türk IBAN'ı, gruplu yazım |
| `Phone.NormalizeTr` / `Phone.IsValidTr` / `Phone.IsMobileTr` | Telefon numaralarını E.164 biçimine çevirir |
| `Plate.IsValid` / `Plate.CityOf` | Araç plakaları |
| `PostalCode.IsValidTr` | Posta kodları |
| `City.FromPlateCode` / `City.ToPlateCode` | 81 il |

### `CSharp.Validation`

| Üye | Açıklama |
| --- | --- |
| `Email.IsValid` | Pratik e-posta kontrolü |
| `Url.IsValid` | Mutlak http(s) adresi |
| `IpAddress.IsV4` / `IpAddress.IsV6` | Katı IPv4, her türlü IPv6 |
| `MacAddress.IsValid` | `00:1A:2B:3C:4D:5E` ya da tireli yazım |
| `HexColor.IsValid` | `#RGB`, `#RRGGBB`, alfa kanallı ya da kanalsız |
| `Luhn.IsValid` | Mod-10 kontrol toplamı |
| `Card.DetectBrand` | Visa, Mastercard, Amex, Troy |
| `Isbn.IsValid10` / `Isbn.IsValid13` | Kitap numaraları |
| `Password.Check` | Şifre gücü ve Türkçe sorun listesi |
| `Base64.IsValid` | Standart Base64 |
| `Json.IsWellFormed` | JSON olarak okunabiliyor mu |
| `DateText.IsValidTr` | `01.12.2026` gibi, imkânsız tarihleri reddeder |

### `CSharp.Validation.Fluent`

| Üye | Açıklama |
| --- | --- |
| `Validator<T>.RuleFor(x => x.Prop)` | Bir özellik için kural tanımlamaya başlar |
| `NotEmpty()` / `Length(min, max)` / `Matches(regex)` / `Must(predicate)` | Kontroller |
| `WithMessage(text)` | Son kontrolün mesajını değiştirir |
| `Validate(instance)` | Bir `ValidationResult` döndürür |
| `ValidationResult.ToDictionary()` | Özelliklere göre gruplanmış hatalar |

## Testleri çalıştırma

```sh
dotnet test
```

## Lisans

MIT, ayrıntılar için [LICENSE](../../../../LICENSE).
