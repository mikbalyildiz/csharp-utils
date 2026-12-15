# CSharp.Result

**English** | [Türkçe](../../../../tr/kodlar/src/CSharp.Result/README.md)

`Result<T>` and `Option<T>` for C#: make failure part of a method's return
type instead of a hidden exception, and chain steps without nested
`if` checks.

## Why

Exceptions are fine for the unexpected. For the expected ("user not
found", "invalid IBAN") they hide failure paths from the signature and
cost a stack trace each time. A `Result<T>` says in the type that a method
can fail, and the compiler makes the caller deal with it.

```csharp
// Before
public User Register(string email) // can it throw? which exceptions?

// After
public Result<User> Register(string email)
```

## Installation

Reference the project (NuGet package coming later):

```sh
dotnet add reference ../csharp-utils/src/CSharp.Result/CSharp.Result.csproj
```

## Quick start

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

A value or an `Error` converts to a `Result<T>` implicitly, so most methods
need no `Result.Ok(...)` noise.

### Async pipelines

```csharp
var receipt = await users.FindAsync(id)           // Task<Result<User>>
    .BindAsync(user => billing.ChargeAsync(user)) // Task<Result<Receipt>>
    .TapAsync(r => mailer.SendAsync(r));
```

### Option for "maybe nothing"

```csharp
Option<string> phone = Option.FromNullable(customer.Phone);

string display = phone
    .Where(p => p.StartsWith("+90"))
    .Map(Format)
    .ValueOr("no phone");
```

### At the edges

```csharp
// Wrap exception-throwing APIs once
Result<Config> config = Result.Try(() => JsonSerializer.Deserialize<Config>(json)!);

// Validate many things, keep the first error
Result<IReadOnlyList<int>> ids = Result.Combine(inputs.Select(ParseId));
```

## API

### `Result<T>`

| Member | Description |
| --- | --- |
| `Result.Ok(value)` / `Result.Fail<T>(error)` | Create a result |
| `Result.Try(func, onException?)` | Turn exceptions into failures |
| `Result.Combine(results)` | All values, or the first error |
| `IsSuccess` / `IsFailure` / `Value` / `Error` | Inspect |
| `Map(f)` | Transform the value |
| `Bind(f)` | Chain a step that can fail |
| `Match(onSuccess, onFailure)` | Handle both cases |
| `MapError(f)` | Transform the error |
| `OnFailure(action)` | Side effect on failure |
| `Ensure(predicate, error)` | Add a condition |
| `Tap(action)` | Side effect on success |
| `ValueOr(fallback)` | Value or a default |
| `ToOption()` | Drop the error |

### `Option<T>`

| Member | Description |
| --- | --- |
| `Option.Some(value)` / `Option<T>.None` | Create an option |
| `Option.FromNullable(value)` | `null` becomes `None` |
| `Map` / `Bind` / `Match` | Same idea as on `Result<T>` |
| `ValueOr(fallback)` | Value or a default |
| `Where(predicate)` | Keep the value only if it matches |
| `ToResult(error)` | Supply an error for `None` |

### `Error`

| Member | Description |
| --- | --- |
| `new Error(code, message)` | Any error |
| `Error.Validation(message)` | Bad input |
| `Error.NotFound(message)` | Missing resource |
| `Error.FromException(ex)` | Used by `Result.Try` |

### Async

`MapAsync`, `BindAsync` and `TapAsync` work on both `Result<T>` and
`Task<Result<T>>`.

## Running the tests

```sh
dotnet test
```

## License

MIT, see [LICENSE](../../../../LICENSE).
