# CSharp.Validation

**English** | [Türkçe](../../../../tr/kodlar/src/CSharp.Validation/README.md)

Validation for the data Turkish applications actually receive: T.C.
Kimlik No, VKN, IBAN, phone numbers, plates, postal codes. Plus the
general-purpose checks (e-mail, IP, card numbers, ISBN, passwords) and a
tiny fluent validator to tie them together. No dependencies.

## Installation

```sh
dotnet add reference ../csharp-utils/src/CSharp.Validation/CSharp.Validation.csproj
```

## Quick start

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

### Fluent validator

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

## How the Turkish checks work

| Identifier | Rule |
| --- | --- |
| T.C. Kimlik No | 11 digits, first ≠ 0, two check digits (see `TcKimlik.cs` for the formula) |
| VKN | 10 digits, last one is a GİB check digit |
| IBAN | `TR` + 24 digits, ISO 13616 mod-97 = 1 |
| Phone | 10 digit national number starting with 2–5 or 850 |
| Plate | Province 01–81, 1–3 letters, 2–5 digits in the allowed combinations |
| Postal code | 5 digits, first two are a province code |

A valid checksum means the number is well formed, not that it belongs to
anyone. `TcKimlik.GenerateForTest()` produces well formed numbers for test
data only.

## API

### `CSharp.Validation.Turkey`

| Member | Description |
| --- | --- |
| `TcKimlik.IsValid` / `TcKimlik.GenerateForTest` | National ID number |
| `Vkn.IsValid` | Company tax number |
| `Iban.IsValid` / `Iban.IsValidTr` / `Iban.Format` | Any IBAN, Turkish IBAN, grouped output |
| `Phone.NormalizeTr` / `Phone.IsValidTr` / `Phone.IsMobileTr` | Phone numbers to E.164 |
| `Plate.IsValid` / `Plate.CityOf` | Vehicle plates |
| `PostalCode.IsValidTr` | Postal codes |
| `City.FromPlateCode` / `City.ToPlateCode` | The 81 provinces |

### `CSharp.Validation`

| Member | Description |
| --- | --- |
| `Email.IsValid` | Pragmatic e-mail check |
| `Url.IsValid` | Absolute http(s) URL |
| `IpAddress.IsV4` / `IpAddress.IsV6` | Strict IPv4, any IPv6 |
| `MacAddress.IsValid` | `00:1A:2B:3C:4D:5E` or with dashes |
| `HexColor.IsValid` | `#RGB`, `#RRGGBB`, with or without alpha |
| `Luhn.IsValid` | Mod-10 checksum |
| `Card.DetectBrand` | Visa, Mastercard, Amex, Troy |
| `Isbn.IsValid10` / `Isbn.IsValid13` | Book numbers |
| `Password.Check` | Strength and a list of problems in Turkish |
| `Base64.IsValid` | Standard Base64 |
| `Json.IsWellFormed` | Parses as JSON |
| `DateText.IsValidTr` | `01.12.2026`, rejects impossible dates |

### `CSharp.Validation.Fluent`

| Member | Description |
| --- | --- |
| `Validator<T>.RuleFor(x => x.Prop)` | Start rules for a property |
| `NotEmpty()` / `Length(min, max)` / `Matches(regex)` / `Must(predicate)` | Checks |
| `WithMessage(text)` | Override the last check's message |
| `Validate(instance)` | Returns a `ValidationResult` |
| `ValidationResult.ToDictionary()` | Errors grouped by property |

## Running the tests

```sh
dotnet test
```

## License

MIT, see [LICENSE](../../../../LICENSE).
