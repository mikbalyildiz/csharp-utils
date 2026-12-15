# CSharp.Result

[English](../../../../en/code/src/CSharp.Result/README.md) | **Türkçe**

C# için `Result<T>` ve `Option<T>`: hatayı gizli bir exception yerine
metodun dönüş tipinin parçası yapar ve adımları iç içe `if` yazmadan
zincirlemenizi sağlar.

## Neden

Exception'lar beklenmeyen durumlar için uygundur. Beklenen durumlarda
("kullanıcı bulunamadı", "geçersiz IBAN") ise hata yollarını metodun
imzasından gizler ve her seferinde bir stack trace maliyeti çıkarır.
`Result<T>` bir metodun başarısız olabileceğini tipin kendisinde söyler ve
derleyici, çağıranı bu durumla ilgilenmeye zorlar.

```csharp
// Before
public User Register(string email) // can it throw? which exceptions?

// After
public Result<User> Register(string email)
```

## Kurulum

Projeyi referans olarak ekleyin (NuGet paketi ileride gelecek):

```sh
dotnet add reference ../csharp-utils/src/CSharp.Result/CSharp.Result.csproj
```

## Hızlı başlangıç

```csharp
using CSharp.Result;

Result<int> ParseAge(string text) =>
    int.TryParse(text, out var age) ? age : Error.Validation("Age must be a number");

var message = ParseAge(input)
    .Ensure(age => age >= 18, Error.Validation("Must be 18 or older"))
    .Map(age => $"Welcome, you are {age}")
    .Match(
        onSuccess: text => text,
        onFailure: error => $"Sorry: {error.Message}");
```

Bir değer ya da bir `Error` kendiliğinden (implicit) `Result<T>`'ye
dönüşür; bu yüzden çoğu metotta `Result.Ok(...)` kalabalığına gerek kalmaz.

### Asenkron zincirler

```csharp
var receipt = await users.FindAsync(id)           // Task<Result<User>>
    .BindAsync(user => billing.ChargeAsync(user)) // Task<Result<Receipt>>
    .TapAsync(r => mailer.SendAsync(r));
```

### "Belki hiçbir şey" için Option

```csharp
Option<string> phone = Option.FromNullable(customer.Phone);

string display = phone
    .Where(p => p.StartsWith("+90"))
    .Map(Format)
    .ValueOr("no phone");
```

### Sınırlarda kullanım

```csharp
// Wrap exception-throwing APIs once
Result<Config> config = Result.Try(() => JsonSerializer.Deserialize<Config>(json)!);

// Validate many things, keep the first error
Result<IReadOnlyList<int>> ids = Result.Combine(inputs.Select(ParseId));
```

## API

### `Result<T>`

| Üye | Açıklama |
| --- | --- |
| `Result.Ok(value)` / `Result.Fail<T>(error)` | Sonuç oluşturur |
| `Result.Try(func, onException?)` | Exception'ları başarısız sonuca çevirir |
| `Result.Combine(results)` | Tüm değerler ya da ilk hata |
| `IsSuccess` / `IsFailure` / `Value` / `Error` | Sonucu inceleme |
| `Map(f)` | Değeri dönüştürür |
| `Bind(f)` | Başarısız olabilecek bir adımı zincirler |
| `Match(onSuccess, onFailure)` | İki durumu da ele alır |
| `MapError(f)` | Hatayı dönüştürür |
| `OnFailure(action)` | Hata durumunda yan etki çalıştırır |
| `Ensure(predicate, error)` | Bir koşul ekler |
| `Tap(action)` | Başarı durumunda yan etki çalıştırır |
| `ValueOr(fallback)` | Değer ya da varsayılan |
| `ToOption()` | Hatayı atıp `Option<T>` döndürür |

### `Option<T>`

| Üye | Açıklama |
| --- | --- |
| `Option.Some(value)` / `Option<T>.None` | Option oluşturur |
| `Option.FromNullable(value)` | `null`, `None` olur |
| `Map` / `Bind` / `Match` | `Result<T>`'dekiyle aynı mantık |
| `ValueOr(fallback)` | Değer ya da varsayılan |
| `Where(predicate)` | Değeri yalnızca koşula uyuyorsa tutar |
| `ToResult(error)` | `None` için bir hata verir |

### `Error`

| Üye | Açıklama |
| --- | --- |
| `new Error(code, message)` | Herhangi bir hata |
| `Error.Validation(message)` | Hatalı girdi |
| `Error.NotFound(message)` | Bulunamayan kaynak |
| `Error.FromException(ex)` | `Result.Try` tarafından kullanılır |

### Asenkron

`MapAsync`, `BindAsync` ve `TapAsync` hem `Result<T>` hem de
`Task<Result<T>>` üzerinde çalışır.

## Testleri çalıştırma

```sh
dotnet test
```

## Lisans

MIT, ayrıntılar için [LICENSE](../../../../LICENSE).
