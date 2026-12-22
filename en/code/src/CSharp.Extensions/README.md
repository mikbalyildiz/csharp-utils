# CSharp.Extensions

**English** | [Türkçe](../../../../tr/kodlar/src/CSharp.Extensions/README.md)

40 extension methods for strings, dates, collections and numbers. The
small helpers that end up copy-pasted between projects, written once, with
Turkish text handled correctly (`ı`/`İ`, slugs, ordinals, relative dates).

## Installation

```sh
dotnet add reference ../csharp-utils/src/CSharp.Extensions/CSharp.Extensions.csproj
```

Then `using CSharp.Extensions;`.

## Quick start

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

### Strings

| Method | Example |
| --- | --- |
| `IsNullOrBlank()` | `"  ".IsNullOrBlank()` → `true` |
| `Truncate(max, ellipsis)` | `"Merhaba dünya".Truncate(8)` → `"Merhaba…"` |
| `ToSlug()` | `"Çok Güzel"` → `"cok-guzel"` |
| `ToTitleCaseTr()` | `"ışık"` → `"Işık"` |
| `RemoveDiacritics()` | `"Şişli"` → `"Sisli"` |
| `ToCamelCase()` | `"user name"` → `"userName"` |
| `ToSnakeCase()` | `"UserName"` → `"user_name"` |
| `ToKebabCase()` | `"UserName"` → `"user-name"` |
| `Left(n)` / `Right(n)` | Safe substring from either end |
| `Reverse()` | Keeps combined characters intact |
| `CountOccurrences(needle)` | Non-overlapping count |
| `Mask(start, end, char)` | Hide the middle of a value |
| `EqualsIgnoreCase(other)` | Null-safe, ordinal |

### Dates

| Method | Description |
| --- | --- |
| `StartOfDay()` / `EndOfDay()` | 00:00 and 23:59:59.9999999 |
| `StartOfWeek(firstDay)` | Monday by default |
| `StartOfMonth()` / `EndOfMonth()` | Month boundaries |
| `IsWeekend()` | Saturday or Sunday |
| `AddBusinessDays(n)` | Skips weekends, works backwards too |
| `Age(today)` | Whole years |
| `ToUnixSeconds()` | Seconds since the Unix epoch |
| `ToRelativeTr(now)` | "az önce", "2 saat önce", "3 gün sonra" |

### Collections

| Method | Description |
| --- | --- |
| `IsNullOrEmpty()` | Null-safe emptiness check |
| `ForEach((item, index) => …)` | Loop with index |
| `Paginate(page, size)` | 1-based paging |
| `Shuffle(random)` | Fisher–Yates, seedable |
| `PickRandom(random)` | Random element |
| `AddRange(items)` | For any `ICollection<T>` |
| `RemoveWhere(predicate)` | Returns the number removed |
| `GetOrAdd(key, factory)` | Dictionary memoisation |
| `Merge(other, overwrite)` | Copy entries between dictionaries |
| `WhereNotNull()` | Filters nulls, fixes nullability |
| `IndexOf(predicate)` | First matching index |
| `JoinToString(sep, lastSep)` | Natural language lists |

### Numbers

| Method | Description |
| --- | --- |
| `IsBetween(min, max)` | Inclusive range check for any `IComparable<T>` |
| `ToFileSize(culture)` | `1536` → `"1,5 KB"` |
| `ToOrdinalTr(asWord)` | `3` → `"3."` or `"3'üncü"` |
| `RoundTo(decimals)` | Rounds halves away from zero |

## Running the tests

```sh
dotnet test
```

## License

MIT, see [LICENSE](../../../../LICENSE).
