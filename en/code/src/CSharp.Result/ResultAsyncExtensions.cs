namespace CSharp.Result;

/// <summary>
/// Async counterparts of <see cref="Result{T}.Map{TOut}"/>, <see cref="Result{T}.Bind{TOut}"/>
/// and <see cref="Result{T}.Tap"/>, so pipelines read the same with or without <c>await</c>.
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
    /// <summary>Applies an async transformation to a successful result.</summary>
    public static async Task<Result<TOut>> MapAsync<T, TOut>(
        this Result<T> result, Func<T, Task<TOut>> map) =>
        result.IsSuccess ? Result.Ok(await map(result.Value).ConfigureAwait(false)) : Result.Fail<TOut>(result.Error);

    /// <summary>Applies an async transformation to a pending result.</summary>
    public static async Task<Result<TOut>> MapAsync<T, TOut>(
        this Task<Result<T>> resultTask, Func<T, Task<TOut>> map) =>
        await (await resultTask.ConfigureAwait(false)).MapAsync(map).ConfigureAwait(false);

    /// <summary>Applies a synchronous transformation to a pending result.</summary>
    public static async Task<Result<TOut>> MapAsync<T, TOut>(
        this Task<Result<T>> resultTask, Func<T, TOut> map) =>
        (await resultTask.ConfigureAwait(false)).Map(map);

    /// <summary>Chains an async operation that can fail.</summary>
    public static async Task<Result<TOut>> BindAsync<T, TOut>(
        this Result<T> result, Func<T, Task<Result<TOut>>> bind) =>
        result.IsSuccess ? await bind(result.Value).ConfigureAwait(false) : Result.Fail<TOut>(result.Error);

    /// <summary>Chains an async operation that can fail onto a pending result.</summary>
    public static async Task<Result<TOut>> BindAsync<T, TOut>(
        this Task<Result<T>> resultTask, Func<T, Task<Result<TOut>>> bind) =>
        await (await resultTask.ConfigureAwait(false)).BindAsync(bind).ConfigureAwait(false);

    /// <summary>Runs an async side effect on success and returns the original result.</summary>
    public static async Task<Result<T>> TapAsync<T>(
        this Result<T> result, Func<T, Task> action)
    {
        if (result.IsSuccess)
            await action(result.Value).ConfigureAwait(false);
        return result;
    }

    /// <summary>Runs an async side effect on a pending result.</summary>
    public static async Task<Result<T>> TapAsync<T>(
        this Task<Result<T>> resultTask, Func<T, Task> action) =>
        await (await resultTask.ConfigureAwait(false)).TapAsync(action).ConfigureAwait(false);
}
