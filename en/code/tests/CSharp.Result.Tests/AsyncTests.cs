using CSharp.Result;

namespace CSharp.Result.Tests;

public class AsyncTests
{
    private static Task<Result<int>> FetchAsync(int id) =>
        Task.FromResult(id > 0 ? Result.Ok(id * 10) : Result.Fail<int>(Error.NotFound($"id {id}")));

    [Fact]
    public async Task MapAsync_works_on_results_and_tasks()
    {
        var direct = await Result.Ok(2).MapAsync(n => Task.FromResult(n + 1));
        var chained = await FetchAsync(1).MapAsync(n => Task.FromResult(n.ToString()));
        var sync = await FetchAsync(1).MapAsync(n => n * 2);

        Assert.Equal(3, direct.Value);
        Assert.Equal("10", chained.Value);
        Assert.Equal(20, sync.Value);
    }

    [Fact]
    public async Task BindAsync_short_circuits_on_failure()
    {
        var calls = 0;
        Task<Result<int>> Next(int n)
        {
            calls++;
            return FetchAsync(n);
        }

        var ok = await FetchAsync(1).BindAsync(Next);
        var failed = await FetchAsync(0).BindAsync(Next);

        Assert.Equal(100, ok.Value);
        Assert.Equal("not_found", failed.Error.Code);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task TapAsync_runs_only_on_success()
    {
        var seen = new List<int>();

        await FetchAsync(3).TapAsync(n => { seen.Add(n); return Task.CompletedTask; });
        await FetchAsync(-3).TapAsync(n => { seen.Add(n); return Task.CompletedTask; });

        Assert.Equal(new[] { 30 }, seen);
    }
}
