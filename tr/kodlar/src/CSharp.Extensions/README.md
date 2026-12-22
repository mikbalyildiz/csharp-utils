# CSharp.Extensions

[English](../../../../en/code/src/CSharp.Extensions/README.md) | **Türkçe**

String, tarih, koleksiyon ve sayılar için 40 extension metot. Projeden
projeye kopyalanan küçük yardımcıların bir kere yazılmış hâli; Türkçe
metinleri (`ı`/`İ`, slug, sıra sayıları, "3 gün önce" gibi göreli tarihler)
doğru işler.

## Kurulum

```sh
dotnet add reference ../csharp-utils/src/CSharp.Extensions/CSharp.Extensions.csproj
```

Ardından `using CSharp.Extensions;` ekleyin.

## Hızlı başlangıç

```csharp
"Çok Güzel Şeyler!".ToSlug();              // "cok-guzel-seyler"
"istanbul".ToTitleCaseTr();                // "İstanbul"
"5355123456".Mask(3, 2);                   // "535*****56"
"UserFirstName".ToSnakeCase();             // "user_first_name"

DateTime.Now.StartOfWeek();                // Monday 00:00
invoiceDate.AddBusinessDays(10);           // skips weekends
comment.CreatedAt.ToRelativeTr();          // "5 dakika önce"

products.Paginate(page: 2, pageSize: 20);
new[] { "elma", "armut", "muz" }.JoinToString(", ", " ve ");  // "elma, armut ve muz"

1536L.ToFileSize();                        // "1,5 KB"
3.ToOrdinalTr(asWord: true);               // "3'üncü"
```

## API

### String'ler

| Metot | Örnek |
| --- | --- |
| `IsNullOrBlank()` | `"  ".IsNullOrBlank()` → `true` |
| `Truncate(max, ellipsis)` | `"Merhaba dünya".Truncate(8)` → `"Merhaba…"` |
| `ToSlug()` | `"Çok Güzel"` → `"cok-guzel"` |
| `ToTitleCaseTr()` | `"ışık"` → `"Işık"` |
| `RemoveDiacritics()` | `"Şişli"` → `"Sisli"` |
| `ToCamelCase()` | `"user name"` → `"userName"` |
| `ToSnakeCase()` | `"UserName"` → `"user_name"` |
| `ToKebabCase()` | `"UserName"` → `"user-name"` |
| `Left(n)` / `Right(n)` | Baştan ya da sondan güvenli alt metin |
| `Reverse()` | Birleşik karakterleri bozmadan ters çevirir |
| `CountOccurrences(needle)` | Çakışmayan tekrar sayısı |
| `Mask(start, end, char)` | Değerin ortasını gizler |
| `EqualsIgnoreCase(other)` | Null güvenli, ordinal karşılaştırma |

### Tarihler

| Metot | Açıklama |
| --- | --- |
| `StartOfDay()` / `EndOfDay()` | 00:00 ve 23:59:59.9999999 |
| `StartOfWeek(firstDay)` | Varsayılan olarak pazartesi |
| `StartOfMonth()` / `EndOfMonth()` | Ayın başı ve sonu |
| `IsWeekend()` | Cumartesi ya da pazar mı |
| `AddBusinessDays(n)` | Hafta sonlarını atlar, geriye doğru da çalışır |
| `Age(today)` | Tam yıl olarak yaş |
| `ToUnixSeconds()` | Unix başlangıcından bu yana geçen saniye |
| `ToRelativeTr(now)` | "az önce", "2 saat önce", "3 gün sonra" |

### Koleksiyonlar

| Metot | Açıklama |
| --- | --- |
| `IsNullOrEmpty()` | Null güvenli boşluk kontrolü |
| `ForEach((item, index) => …)` | İndeksli döngü |
| `Paginate(page, size)` | 1'den başlayan sayfalama |
| `Shuffle(random)` | Fisher–Yates karıştırma, tohum verilebilir |
| `PickRandom(random)` | Rastgele bir eleman |
| `AddRange(items)` | Her `ICollection<T>` için |
| `RemoveWhere(predicate)` | Silinen eleman sayısını döndürür |
| `GetOrAdd(key, factory)` | Dictionary üzerinde önbellekleme |
| `Merge(other, overwrite)` | Dictionary'ler arasında kayıt kopyalar |
| `WhereNotNull()` | Null'ları ayıklar, nullability tipini düzeltir |
| `IndexOf(predicate)` | Koşula uyan ilk indeks |
| `JoinToString(sep, lastSep)` | "elma, armut ve muz" gibi doğal liste |

### Sayılar

| Metot | Açıklama |
| --- | --- |
| `IsBetween(min, max)` | Her `IComparable<T>` için sınırlar dahil aralık kontrolü |
| `ToFileSize(culture)` | `1536` → `"1,5 KB"` |
| `ToOrdinalTr(asWord)` | `3` → `"3."` ya da `"3'üncü"` |
| `RoundTo(decimals)` | Yarımları sıfırdan uzağa yuvarlar |

## Testleri çalıştırma

```sh
dotnet test
```

## Lisans

MIT, ayrıntılar için [LICENSE](../../../../LICENSE).
