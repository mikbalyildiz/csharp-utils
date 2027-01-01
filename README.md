# csharp-utils

[![ci](https://github.com/mikbalyildiz/csharp-utils/actions/workflows/ci.yml/badge.svg)](https://github.com/mikbalyildiz/csharp-utils/actions/workflows/ci.yml)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4)
![License: MIT](https://img.shields.io/badge/License-MIT-yellow)

C# diliyle ilgili kod, araç ve bilgileri tek yerde topladığım depo. (A repository where I collect C# code, tools and knowledge in one place.)
Her şeyin bir Türkçe bir de İngilizce hali var. (Everything comes in both Turkish and English.)

## Projeler (Projects)

Kopyalayıp hemen çalıştırabileceğin 8 hazır .NET 8 projesi [projeler/](projeler/) klasöründe. (Eight ready-to-run .NET 8 projects are in [projeler/](projeler/).)

- [Yoklama](projeler/Yoklama/): öğretmenler için yoklama ve devamsızlık raporu. (Attendance tracker for teachers.)
- [KitapApi](projeler/KitapApi/): kütüphane için ödünç/iade kurallı Minimal API. (Library Minimal API.)
- [Butce](projeler/Butce/): gelir/gider ve aylık bütçe raporu. (Personal budget tracker.)
- [SifreAraci](projeler/SifreAraci/): şifre üretme, güç ölçme ve hash. (Password generator and strength checker.)
- [LogAnaliz](projeler/LogAnaliz/): Nginx/Apache log analizi ve şüpheli istek tespiti. (Access log analyzer.)
- [Yedekle](projeler/Yedekle/): artımlı yedekleme ve geri yükleme. (Incremental backup tool.)
- [KodSayaci](projeler/KodSayaci/): dillere göre kod satırı sayacı. (Lines-of-code counter.)
- [TopluAdlandir](projeler/TopluAdlandir/): önizlemeli ve geri alınabilir toplu yeniden adlandırma. (Batch file renamer.)

Katkı kuralları: [Türkçe](tr/KATKI.md) · [English](en/CONTRIBUTING.md) (Contributing guide)

Lisans: MIT, [LICENSE](LICENSE). (License: MIT.)
## Yapı (Layout)

```
tr/                      Türkçe (Turkish)
├── kodlar/              Türkçe yorumlu kodlar (code with Turkish comments)
├── araclar/             araçlar (tools)
└── notlar/              notlar (notes)
en/                      İngilizce (English)
├── code/                İngilizce yorumlu kodlar (code with English comments)
├── tools/               araçlar (tools)
└── notes/               notlar (notes)
```

`tr/kodlar` ile `en/code` aynı kodu içerir, yalnızca yorumlar ve belgeler farklı dildedir. (`tr/kodlar` and `en/code` hold the same code; only the comments and documentation differ.)
Her iki klasörde de bir `CSharp.Utils.sln`, `src/` altında kütüphaneler ve `tests/` altında xUnit projeleri var. (Each folder has a `CSharp.Utils.sln`, the libraries under `src/` and the xUnit projects under `tests/`.)

## Kodlar (Code)

| Kütüphane (Library) | İçerik (Contents) | Türkçe | English |
| --- | --- | --- | --- |
| CSharp.Result | `Result<T>`, `Option<T>` ve `Error`; `Map`, `Bind`, `Match` ve async sürümleri (with `Map`, `Bind`, `Match` and async versions) | [tr/kodlar](tr/kodlar/src/CSharp.Result/) | [en/code](en/code/src/CSharp.Result/) |
| CSharp.Extensions | Metin, tarih, koleksiyon ve sayılar için Türkçe uyumlu extension metotlar (Turkish-aware extension methods for strings, dates, collections and numbers) | [tr/kodlar](tr/kodlar/src/CSharp.Extensions/) | [en/code](en/code/src/CSharp.Extensions/) |
| CSharp.Validation | T.C. Kimlik No, VKN, IBAN, telefon, plaka ve posta kodu kontrolleri, küçük bir fluent doğrulayıcı (Turkish ID, tax number, IBAN, phone, plate and postal code checks, a small fluent validator) | [tr/kodlar](tr/kodlar/src/CSharp.Validation/) | [en/code](en/code/src/CSharp.Validation/) |

Hiçbir bağımlılığı yok, nullable açık ve uyarılar hata sayılıyor. (No dependencies, nullable is enabled and warnings are treated as errors.)

## Araçlar ve notlar (Tools and notes)

C# ile yazılmış küçük araçlar [tr/araclar](tr/araclar/) ve [en/tools](en/tools/) klasörlerinde. (Small tools written in C# are in [tr/araclar](tr/araclar/) and [en/tools](en/tools/).)
async/await, LINQ ve nullable tipler gibi konulardaki notlar [tr/notlar](tr/notlar/) ve [en/notes](en/notes/) klasörlerinde. (Notes on topics such as async/await, LINQ and nullable types are in [tr/notlar](tr/notlar/) and [en/notes](en/notes/).)

İlk araç [yaziyla](tr/araclar/yaziyla/): tutarları fatura ve çek için Türkçe yazıyla yazan bir komut satırı aracı. (The first tool, [yaziyla](en/tools/yaziyla/), writes amounts in Turkish words for invoices and cheques.)

## Kullanım (Usage)

İhtiyacın olan projeyi referans olarak ekle, NuGet paketleri ileride gelebilir. (Reference the project you need, NuGet packages may come later.)

```sh
dotnet add reference ../csharp-utils/en/code/src/CSharp.Result/CSharp.Result.csproj
```

## Derleme ve test (Building and testing)

```sh
dotnet test en/code/CSharp.Utils.sln
dotnet test tr/kodlar/CSharp.Utils.sln
```

## Katkı (Contributing)

Katkı kurallarını [Türkçe](tr/KATKI.md) ya da [İngilizce](en/CONTRIBUTING.md) okuyabilirsin. (You can read the contributing guide in [Turkish](tr/KATKI.md) or [English](en/CONTRIBUTING.md).)

## Lisans (License)

MIT lisansı ile dağıtılır, ayrıntılar [LICENSE](LICENSE) dosyasında. (Released under the MIT license, see [LICENSE](LICENSE) for details.)
