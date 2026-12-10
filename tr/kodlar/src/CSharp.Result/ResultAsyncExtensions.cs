namespace CSharp.Result;

/// <summary>
/// <see cref="Result{T}.Map{TOut}"/>, <see cref="Result{T}.Bind{TOut}"/> ve
/// <see cref="Result{T}.Tap"/> metotlarının async karşılıkları; zincirler <c>await</c> olsa da olmasa da aynı okunur.
/// </summary>
/// <example>
/// <code>
/// var result = await repository.FindAsync(id)          // Task&lt;Result&lt;User&gt;&gt;
///     .BindAsync(user =&gt; billing.ChargeAsync(user))    // Task&lt;Result&lt;Receipt&gt;&gt;
///     .TapAsync(receipt =&gt; mailer.SendAsync(receipt));
/// </code>
/// </example>
public static class ResultAsyncExtensions
{
    /// <summary>Başarılı bir result'a async bir dönüşüm uygular.</summary>
    public static async Task<Result<TOut>> MapAsync<T, TOut>(
        this Result<T> result, Func<T, Task<TOut>> map) =>
        result.IsSuccess ? Result.Ok(await map(result.Value).ConfigureAwait(false)) : Result.Fail<TOut>(result.Error);

    /// <summary>Bekleyen bir result'a async bir dönüşüm uygular.</summary>
    public static async Task<Result<TOut>> MapAsync<T, TOut>(
        this Task<Result<T>> resultTask, Func<T, Task<TOut>> map) =>
        await (await resultTask.ConfigureAwait(false)).MapAsync(map).ConfigureAwait(false);

    /// <summary>Bekleyen bir result'a senkron bir dönüşüm uygular.</summary>
    public static async Task<Result<TOut>> MapAsync<T, TOut>(
        this Task<Result<T>> resultTask, Func<T, TOut> map) =>
        (await resultTask.ConfigureAwait(false)).Map(map);

    /// <summary>Başarısız olabilecek async bir işlemi zincire ekler.</summary>
    public static async Task<Result<TOut>> BindAsync<T, TOut>(
        this Result<T> result, Func<T, Task<Result<TOut>>> bind) =>
        result.IsSuccess ? await bind(result.Value).ConfigureAwait(false) : Result.Fail<TOut>(result.Error);

    /// <summary>Başarısız olabilecek async bir işlemi bekleyen bir result'a zincirler.</summary>
    public static async Task<Result<TOut>> BindAsync<T, TOut>(
        this Task<Result<T>> resultTask, Func<T, Task<Result<TOut>>> bind) =>
        await (await resultTask.ConfigureAwait(false)).BindAsync(bind).ConfigureAwait(false);

    /// <summary>Başarıda async bir yan etki çalıştırır ve asıl result'ı döndürür.</summary>
    public static async Task<Result<T>> TapAsync<T>(
        this Result<T> result, Func<T, Task> action)
    {
        if (result.IsSuccess)
            await action(result.Value).ConfigureAwait(false);
        return result;
    }

    /// <summary>Bekleyen bir result üzerinde async bir yan etki çalıştırır.</summary>
    public static async Task<Result<T>> TapAsync<T>(
        this Task<Result<T>> resultTask, Func<T, Task> action) =>
        await (await resultTask.ConfigureAwait(false)).TapAsync(action).ConfigureAwait(false);
}
