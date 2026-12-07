using CSharp.Result;

namespace CSharp.Result.Tests;

public class OptionTests
{
    private static readonly Dictionary<string, string> Capitals = new()
    {
        ["TR"] = "Ankara",
        ["DE"] = "Berlin",
    };

    private static Option<string> CapitalOf(string country) =>
        Option.FromNullable(Capitals.GetValueOrDefault(country));

    [Fact]
    public void Some_and_None_report_presence()
    {
        Assert.True(Option.Some(1).HasValue);
        Assert.True(Option<int>.None.IsNone);
        Assert.Throws<ArgumentNullException>(() => Option.Some<string>(null!));
    }

    [Fact]
    public void FromNullable_handles_references_and_nullable_structs()
    {
        Assert.True(CapitalOf("TR").HasValue);
        Assert.True(CapitalOf("XX").IsNone);

        int? missing = null;
        int? present = 3;
        Assert.True(Option.FromNullable(missing).IsNone);
        Assert.Equal(Option.Some(3), Option.FromNullable(present));
    }

    [Fact]
    public void Map_and_Bind_skip_None()
    {
        Assert.Equal(Option.Some(6), CapitalOf("TR").Map(c => c.Length));
        Assert.True(CapitalOf("XX").Map(c => c.Length).IsNone);

        Option<char> FirstLetter(string s) => s.Length > 0 ? Option.Some(s[0]) : Option<char>.None;
        Assert.Equal(Option.Some('B'), CapitalOf("DE").Bind(FirstLetter));
    }

    [Fact]
    public void Map_to_null_becomes_None()
    {
        Assert.True(CapitalOf("TR").Map<string?>(_ => null).IsNone);
    }

    [Fact]
    public void Match_and_ValueOr()
    {
        Assert.Equal("Ankara", CapitalOf("TR").Match(c => c, () => "?"));
        Assert.Equal("?", CapitalOf("XX").Match(c => c, () => "?"));
        Assert.Equal("unknown", CapitalOf("XX").ValueOr("unknown"));
    }

    [Fact]
    public void Where_filters_the_value()
    {
        Assert.True(CapitalOf("TR").Where(c => c.StartsWith('A')).HasValue);
        Assert.True(CapitalOf("DE").Where(c => c.StartsWith('A')).IsNone);
    }

    [Fact]
    public void ToResult_supplies_an_error_for_None()
    {
        var missing = Error.NotFound("no capital");

        Assert.Equal("Berlin", CapitalOf("DE").ToResult(missing).Value);
        Assert.Equal(missing, CapitalOf("XX").ToResult(missing).Error);
    }

    [Fact]
    public void Equality_compares_contents()
    {
        Assert.True(Option.Some("a") == Option.Some("a"));
        Assert.True(Option.Some("a") != Option.Some("b"));
        Assert.True(Option<string>.None == default);
        Assert.Equal("Some(a)", Option.Some("a").ToString());
        Assert.Equal("None", Option<string>.None.ToString());
    }
}
