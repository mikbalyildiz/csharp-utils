namespace CSharp.Result;

/// <summary>
/// Olmayabilecek bir değer. "Hiçbir şey" normal bir cevap olduğunda, örneğin
/// eşleşme bulamayan bir aramada, <c>null</c> yerine bunu tercih edin.
/// </summary>
public readonly struct Option<T> : IEquatable<Option<T>>
{
    private readonly T? _value;

    private Option(T value)
    {
        _value = value;
        HasValue = true;
    }

    /// <summary>Bir değer varsa true.</summary>
    public bool HasValue { get; }

    /// <summary>Değer yoksa true.</summary>
    public bool IsNone => !HasValue;

    /// <summary>Değeri olmayan bir option.</summary>
    public static Option<T> None => default;

    /// <summary>Null olmayan bir değeri sarar.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> null.</exception>
    public static Option<T> Some(T value) =>
        value is null ? throw new ArgumentNullException(nameof(value)) : new Option<T>(value);

    /// <summary>Değer varsa onu dönüştürür.</summary>
    public Option<TOut> Map<TOut>(Func<T, TOut> map) =>
        HasValue ? Option.FromNullable(map(_value!)) : Option<TOut>.None;

    /// <summary>Kendisi de boş dönebilecek bir aramayı zincire ekler.</summary>
    public Option<TOut> Bind<TOut>(Func<T, Option<TOut>> bind) =>
        HasValue ? bind(_value!) : Option<TOut>.None;

    /// <summary>Hem değerin olduğu hem de olmadığı durumu ele alır.</summary>
    public TOut Match<TOut>(Func<T, TOut> some, Func<TOut> none) =>
        HasValue ? some(_value!) : none();

    /// <summary>Değer; yoksa <paramref name="fallback"/>.</summary>
    public T ValueOr(T fallback) => HasValue ? _value! : fallback;

    /// <summary>Değeri yalnızca <paramref name="predicate"/> koşulunu sağlıyorsa tutar.</summary>
    public Option<T> Where(Func<T, bool> predicate) =>
        HasValue && predicate(_value!) ? this : None;

    /// <summary>Result'a çevirir; değer yoksa <paramref name="error"/> kullanılır.</summary>
    public Result<T> ToResult(Error error) =>
        HasValue ? Result.Ok(_value!) : Result.Fail<T>(error);

    /// <inheritdoc />
    public bool Equals(Option<T> other) =>
        HasValue == other.HasValue &&
        (!HasValue || EqualityComparer<T>.Default.Equals(_value, other._value));

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Option<T> other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HasValue ? _value!.GetHashCode() : 0;

    /// <summary>Eşitlik operatörü.</summary>
    public static bool operator ==(Option<T> left, Option<T> right) => left.Equals(right);

    /// <summary>Eşitsizlik operatörü.</summary>
    public static bool operator !=(Option<T> left, Option<T> right) => !left.Equals(right);

    /// <inheritdoc />
    public override string ToString() => HasValue ? $"Some({_value})" : "None";
}

/// <summary><see cref="Option{T}"/> için fabrika metotları.</summary>
public static class Option
{
    /// <summary>Null olmayan bir değeri sarar.</summary>
    public static Option<T> Some<T>(T value) => Option<T>.Some(value);

    /// <summary>Null olmayan değer için Some, null için None.</summary>
    public static Option<T> FromNullable<T>(T? value) =>
        value is null ? Option<T>.None : Option<T>.Some(value);

    /// <summary>Bir değer için Some, null için None.</summary>
    public static Option<T> FromNullable<T>(T? value) where T : struct =>
        value.HasValue ? Option<T>.Some(value.Value) : Option<T>.None;
}
