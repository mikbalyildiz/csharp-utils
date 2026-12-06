namespace CSharp.Result;

/// <summary>
/// A value that may be absent. Prefer it to <c>null</c> when "nothing" is a
/// normal answer, for example a lookup that finds no match.
/// </summary>
public readonly struct Option<T> : IEquatable<Option<T>>
{
    private readonly T? _value;

    private Option(T value)
    {
        _value = value;
        HasValue = true;
    }

    /// <summary>True when a value is present.</summary>
    public bool HasValue { get; }

    /// <summary>True when no value is present.</summary>
    public bool IsNone => !HasValue;

    /// <summary>An option without a value.</summary>
    public static Option<T> None => default;

    /// <summary>Wraps a non-null value.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
    public static Option<T> Some(T value) =>
        value is null ? throw new ArgumentNullException(nameof(value)) : new Option<T>(value);

    /// <summary>Transforms the value if present.</summary>
    public Option<TOut> Map<TOut>(Func<T, TOut> map) =>
        HasValue ? Option.FromNullable(map(_value!)) : Option<TOut>.None;

    /// <summary>Chains a lookup that may itself return nothing.</summary>
    public Option<TOut> Bind<TOut>(Func<T, Option<TOut>> bind) =>
        HasValue ? bind(_value!) : Option<TOut>.None;

    /// <summary>Handles both the present and the absent case.</summary>
    public TOut Match<TOut>(Func<T, TOut> some, Func<TOut> none) =>
        HasValue ? some(_value!) : none();

    /// <summary>The value, or <paramref name="fallback"/> when absent.</summary>
    public T ValueOr(T fallback) => HasValue ? _value! : fallback;

    /// <summary>Keeps the value only when it satisfies <paramref name="predicate"/>.</summary>
    public Option<T> Where(Func<T, bool> predicate) =>
        HasValue && predicate(_value!) ? this : None;

    /// <summary>Converts to a result, using <paramref name="error"/> when the value is absent.</summary>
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

    /// <summary>Equality operator.</summary>
    public static bool operator ==(Option<T> left, Option<T> right) => left.Equals(right);

    /// <summary>Inequality operator.</summary>
    public static bool operator !=(Option<T> left, Option<T> right) => !left.Equals(right);

    /// <inheritdoc />
    public override string ToString() => HasValue ? $"Some({_value})" : "None";
}

/// <summary>Factory methods for <see cref="Option{T}"/>.</summary>
public static class Option
{
    /// <summary>Wraps a non-null value.</summary>
    public static Option<T> Some<T>(T value) => Option<T>.Some(value);

    /// <summary>Some for a non-null value, None for null.</summary>
    public static Option<T> FromNullable<T>(T? value) =>
        value is null ? Option<T>.None : Option<T>.Some(value);

    /// <summary>Some for a value, None for null.</summary>
    public static Option<T> FromNullable<T>(T? value) where T : struct =>
        value.HasValue ? Option<T>.Some(value.Value) : Option<T>.None;
}
