namespace CSharp.Result;

/// <summary>
/// Ya bir <typeparamref name="T"/> üreten ya da bir <see cref="Error"/> ile başarısız
/// olan bir işlemin sonucu. Bir result asla ikisi birden değildir, hiçbiri de değildir.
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

    /// <summary>İşlem başarılı olduğunda true.</summary>
    public bool IsSuccess { get; }

    /// <summary>İşlem başarısız olduğunda true.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>Başarılı bir result'ın değeri.</summary>
    /// <exception cref="InvalidOperationException">Result başarısız.</exception>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot read the value of a failed result ({_error}).");

    /// <summary>Başarısız bir result'ın hatası.</summary>
    /// <exception cref="InvalidOperationException">Result başarılı.</exception>
    public Error Error => IsFailure
        ? _error!
        : throw new InvalidOperationException("A successful result has no error.");

    internal static Result<T> Success(T value) => new(value);

    internal static Result<T> Failure(Error error) =>
        new(error ?? throw new ArgumentNullException(nameof(error)));

    /// <summary>Bir değeri başarılı bir result içine sarar.</summary>
    public static implicit operator Result<T>(T value) => Success(value);

    /// <summary>Bir hatayı başarısız bir result içine sarar.</summary>
    public static implicit operator Result<T>(Error error) => Failure(error);

    /// <summary>Başarılı bir result'ın değerini dönüştürür; başarısızlıklar olduğu gibi geçer.</summary>
    public Result<TOut> Map<TOut>(Func<T, TOut> map) =>
        IsSuccess ? Result<TOut>.Success(map(_value!)) : Result<TOut>.Failure(_error!);

    /// <summary>Kendisi de başarısız olabilecek başka bir işlemi zincire ekler.</summary>
    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> bind) =>
        IsSuccess ? bind(_value!) : Result<TOut>.Failure(_error!);

    /// <summary>İki durumu da ele alarak result'ı tek bir değere indirger.</summary>
    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Error, TOut> onFailure) =>
        IsSuccess ? onSuccess(_value!) : onFailure(_error!);

    /// <summary>Başarısız bir result'ın hatasını dönüştürür; başarılılar olduğu gibi geçer.</summary>
    public Result<T> MapError(Func<Error, Error> map) =>
        IsSuccess ? this : Failure(map(_error!));

    /// <summary>Result başarısızsa <paramref name="action"/> metodunu hatayla çalıştırır.</summary>
    public Result<T> OnFailure(Action<Error> action)
    {
        if (IsFailure)
            action(_error!);
        return this;
    }

    /// <summary><paramref name="predicate"/> sağlanmazsa başarıyı başarısızlığa çevirir.</summary>
    public Result<T> Ensure(Func<T, bool> predicate, Error error) =>
        IsSuccess && !predicate(_value!) ? Failure(error) : this;

    /// <summary>Başarılı bir result'ın değeriyle bir yan etki çalıştırır.</summary>
    public Result<T> Tap(Action<T> action)
    {
        if (IsSuccess)
            action(_value!);
        return this;
    }

    /// <summary>Değer; result başarısızsa <paramref name="fallback"/>.</summary>
    public T ValueOr(T fallback) => IsSuccess ? _value! : fallback;

    /// <summary>Değer; result başarısızsa hatadan hesaplanan bir değer.</summary>
    public T ValueOr(Func<Error, T> fallback) => IsSuccess ? _value! : fallback(_error!);

    /// <summary>Hatayı bırakır: başarı Some, başarısızlık None olur.</summary>
    public Option<T> ToOption() => IsSuccess ? Option<T>.Some(_value!) : Option<T>.None;

    /// <inheritdoc />
    public override string ToString() => IsSuccess ? $"Ok({_value})" : $"Fail({_error})";
}

/// <summary><see cref="Result{T}"/> için fabrika metotları.</summary>
public static class Result
{
    /// <summary>Başarılı bir result oluşturur.</summary>
    public static Result<T> Ok<T>(T value) => Result<T>.Success(value);

    /// <summary>Başarısız bir result oluşturur.</summary>
    public static Result<T> Fail<T>(Error error) => Result<T>.Failure(error);

    /// <summary>Doğrulama hatasıyla başarısız bir result oluşturur.</summary>
    public static Result<T> Fail<T>(string message) => Result<T>.Failure(Error.Validation(message));

    /// <summary>
    /// <paramref name="func"/> fonksiyonunu çalıştırır ve fırlattığı her exception'ı
    /// başarısız bir result'a çevirir. Exception kullanan API'lerin result kullanan kodla buluştuğu sınırda kullanın.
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
    /// Tüm result'lar başarılıysa tüm değerlerle başarılı olur; aksi halde sıradaki
    /// ilk hatayla başarısız olur.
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
