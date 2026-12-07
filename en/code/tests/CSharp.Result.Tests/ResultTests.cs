using CSharp.Result;

namespace CSharp.Result.Tests;

public class ResultTests
{
    private static Result<int> ParsePositive(string text) =>
        int.TryParse(text, out var n) && n > 0
            ? n
            : Error.Validation($"'{text}' is not a positive number");

    [Fact]
    public void Ok_holds_value()
    {
        var result = Result.Ok(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void Fail_holds_error()
    {
        var result = Result.Fail<int>(Error.NotFound("no such user"));

        Assert.True(result.IsFailure);
        Assert.Equal("not_found", result.Error.Code);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Fail_with_message_creates_validation_error()
    {
        var result = Result.Fail<string>("name is required");

        Assert.Equal(Error.Validation("name is required"), result.Error);
    }

    [Fact]
    public void Implicit_conversions_work_from_value_and_error()
    {
        Assert.True(ParsePositive("7").IsSuccess);
        Assert.True(ParsePositive("-1").IsFailure);
    }

    [Fact]
    public void Map_transforms_success_and_skips_failure()
    {
        Assert.Equal(14, ParsePositive("7").Map(n => n * 2).Value);

        var called = false;
        var failed = ParsePositive("x").Map(n => { called = true; return n; });
        Assert.True(failed.IsFailure);
        Assert.False(called);
    }

    [Fact]
    public void Bind_chains_fallible_steps()
    {
        Result<int> Half(int n) => n % 2 == 0 ? n / 2 : Error.Validation("odd");

        Assert.Equal(4, ParsePositive("8").Bind(Half).Value);
        Assert.Equal("odd", ParsePositive("9").Bind(Half).Error.Message);
        Assert.Equal("validation", ParsePositive("?").Bind(Half).Error.Code);
    }

    [Fact]
    public void Match_handles_both_cases()
    {
        string Describe(Result<int> r) => r.Match(n => $"ok {n}", e => $"error {e.Code}");

        Assert.Equal("ok 3", Describe(Result.Ok(3)));
        Assert.Equal("error not_found", Describe(Error.NotFound("x")));
    }

    [Fact]
    public void MapError_rewrites_only_failures()
    {
        var rewritten = ParsePositive("x").MapError(e => e with { Code = "input" });
        Assert.Equal("input", rewritten.Error.Code);

        var untouched = ParsePositive("5").MapError(_ => throw new InvalidOperationException());
        Assert.Equal(5, untouched.Value);
    }

    [Fact]
    public void OnFailure_and_Tap_run_side_effects_on_the_right_branch()
    {
        var log = new List<string>();

        ParsePositive("2").Tap(n => log.Add($"tap {n}")).OnFailure(e => log.Add("fail"));
        ParsePositive("z").Tap(n => log.Add($"tap {n}")).OnFailure(e => log.Add("fail"));

        Assert.Equal(new[] { "tap 2", "fail" }, log);
    }

    [Fact]
    public void Ensure_adds_a_condition()
    {
        var tooBig = Error.Validation("too big");

        Assert.True(ParsePositive("5").Ensure(n => n < 10, tooBig).IsSuccess);
        Assert.Equal(tooBig, ParsePositive("50").Ensure(n => n < 10, tooBig).Error);
    }

    [Fact]
    public void ValueOr_returns_fallback_on_failure()
    {
        Assert.Equal(5, ParsePositive("5").ValueOr(0));
        Assert.Equal(0, ParsePositive("x").ValueOr(0));
        Assert.Equal(-1, ParsePositive("x").ValueOr(e => -1));
    }

    [Fact]
    public void Try_captures_exceptions()
    {
        var ok = Result.Try(() => int.Parse("12"));
        var failed = Result.Try(() => int.Parse("twelve"));
        var custom = Result.Try<int>(() => throw new TimeoutException(), _ => new Error("timeout", "slow"));

        Assert.Equal(12, ok.Value);
        Assert.Equal("unexpected", failed.Error.Code);
        Assert.Equal("timeout", custom.Error.Code);
    }

    [Fact]
    public void Combine_collects_values_or_returns_first_error()
    {
        var all = Result.Combine(ParsePositive("1"), ParsePositive("2"), ParsePositive("3"));
        Assert.Equal(new[] { 1, 2, 3 }, all.Value);

        var mixed = Result.Combine(ParsePositive("1"), ParsePositive("a"), ParsePositive("b"));
        Assert.Contains("'a'", mixed.Error.Message);
    }

    [Fact]
    public void ToOption_drops_the_error()
    {
        Assert.Equal(Option.Some(4), ParsePositive("4").ToOption());
        Assert.Equal(Option<int>.None, ParsePositive("x").ToOption());
    }

    [Fact]
    public void ToString_is_readable()
    {
        Assert.Equal("Ok(1)", Result.Ok(1).ToString());
        Assert.Equal("Fail(not_found: gone)", Result.Fail<int>(Error.NotFound("gone")).ToString());
    }
}
