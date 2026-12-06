namespace CSharp.Result;

/// <summary>
/// The outcome of an operation that either produced a <typeparamref name="T"/>
/// or failed with an <see cref="Error"/>. A result is never both and never neither.
/// </summary>
/// <example>
/// <code>
/// Result&lt;User&gt; result = repository.Find(id)
///     .Ensure(u =&gt; u.IsActive, Error.Validation("User is disabled"))
///     .Map(u =&gt; u with { LastSeen = DateTime.UtcNow });
///
/// return result.Match(
///     onSuccess: user =&gt; Ok(user),
///     onFailure: error =&gt; NotFound(error.Message));
/// </code>
/// </example>
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Error? _error;

    private Result(T value)
    {
        _value = value;
        IsSuccess = true;
    }

    private Result(Error error)
    {
        _error = error;
        IsSuccess = false;
    }

    /// <summary>True when the operation succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>True when the operation failed.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>The value of a successful result.</summary>
    /// <exception cref="InvalidOperationException">The result is a failure.</exception>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot read the value of a failed result ({_error}).");

    /// <summary>The error of a failed result.</summary>
    /// <exception cref="InvalidOperationException">The result is a success.</exception>
    public Error Error => IsFailure
        ? _error!
        : throw new InvalidOperationException("A successful result has no error.");

    internal static Result<T> Success(T value) => new(value);

    internal static Result<T> Failure(Error error) =>
        new(error ?? throw new ArgumentNullException(nameof(error)));

    /// <summary>Wraps a value in a successful result.</summary>
    public static implicit operator Result<T>(T value) => Success(value);

    /// <summary>Wraps an error in a failed result.</summary>
    public static implicit operator Result<T>(Error error) => Failure(error);

    /// <summary>Transforms the value of a successful result; failures pass through.</summary>
    public Result<TOut> Map<TOut>(Func<T, TOut> map) =>
        IsSuccess ? Result<TOut>.Success(map(_value!)) : Result<TOut>.Failure(_error!);

    /// <summary>Chains another operation that can itself fail.</summary>
    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> bind) =>
        IsSuccess ? bind(_value!) : Result<TOut>.Failure(_error!);

    /// <summary>Collapses the result into a single value by handling both cases.</summary>
    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Error, TOut> onFailure) =>
        IsSuccess ? onSuccess(_value!) : onFailure(_error!);

    /// <summary>Transforms the error of a failed result; successes pass through.</summary>
    public Result<T> MapError(Func<Error, Error> map) =>
        IsSuccess ? this : Failure(map(_error!));

    /// <summary>Runs <paramref name="action"/> with the error when the result failed.</summary>
    public Result<T> OnFailure(Action<Error> action)
    {
        if (IsFailure)
            action(_error!);
        return this;
    }

    /// <summary>Turns a success into a failure when <paramref name="predicate"/> does not hold.</summary>
    public Result<T> Ensure(Func<T, bool> predicate, Error error) =>
        IsSuccess && !predicate(_value!) ? Failure(error) : this;

    /// <summary>Runs a side effect with the value of a successful result.</summary>
    public Result<T> Tap(Action<T> action)
    {
        if (IsSuccess)
            action(_value!);
        return this;
    }

    /// <summary>The value, or <paramref name="fallback"/> when the result failed.</summary>
    public T ValueOr(T fallback) => IsSuccess ? _value! : fallback;

    /// <summary>The value, or one computed from the error when the result failed.</summary>
    public T ValueOr(Func<Error, T> fallback) => IsSuccess ? _value! : fallback(_error!);

    /// <summary>Drops the error: a success becomes Some, a failure becomes None.</summary>
    public Option<T> ToOption() => IsSuccess ? Option<T>.Some(_value!) : Option<T>.None;

    /// <inheritdoc />
    public override string ToString() => IsSuccess ? $"Ok({_value})" : $"Fail({_error})";
}

/// <summary>Factory methods for <see cref="Result{T}"/>.</summary>
public static class Result
{
    /// <summary>Creates a successful result.</summary>
    public static Result<T> Ok<T>(T value) => Result<T>.Success(value);

    /// <summary>Creates a failed result.</summary>
    public static Result<T> Fail<T>(Error error) => Result<T>.Failure(error);

    /// <summary>Creates a failed result with a validation error.</summary>
    public static Result<T> Fail<T>(string message) => Result<T>.Failure(Error.Validation(message));

    /// <summary>
    /// Runs <paramref name="func"/> and converts any exception it throws into a
    /// failed result. Use it at the edge where exception-based APIs meet result-based code.
    /// </summary>
    public static Result<T> Try<T>(Func<T> func, Func<Exception, Error>? onException = null)
    {
        try
        {
            return Result<T>.Success(func());
        }
        catch (Exception ex)
        {
            return Result<T>.Failure((onException ?? Error.FromException)(ex));
        }
    }

    /// <summary>
    /// Succeeds with every value when all results succeed; otherwise fails with
    /// the first error, in order.
    /// </summary>
    public static Result<IReadOnlyList<T>> Combine<T>(IEnumerable<Result<T>> results)
    {
        var values = new List<T>();
        foreach (var result in results)
        {
            if (result.IsFailure)
                return Result<IReadOnlyList<T>>.Failure(result.Error);
            values.Add(result.Value);
        }
        return Result<IReadOnlyList<T>>.Success(values);
    }

    /// <inheritdoc cref="Combine{T}(IEnumerable{Result{T}})"/>
    public static Result<IReadOnlyList<T>> Combine<T>(params Result<T>[] results) =>
        Combine((IEnumerable<Result<T>>)results);
}
