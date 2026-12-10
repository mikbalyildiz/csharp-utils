using KodSayaci;

namespace KodSayaci.Tests;

public class LineCounterTests
{
    private static Language Lang(string extension) => Language.ByExtension[extension];

    [Fact]
    public void CSharp_SeparatesCodeCommentsAndBlanks()
    {
        const string source = """
            // header comment
            using System;

            /* block
               still block */
            class A { } // trailing comment counts as code
            """;

        var counts = LineCounter.Count(source, Lang(".cs"));

        Assert.Equal(new LineCounts(Code: 2, Comment: 3, Blank: 1), counts);
    }

    [Fact]
    public void CommentMarkersInsideStrings_AreTreatedAsCode()
    {
        const string source = """
            var url = "http://example.com"; 
            var glob = "/* not a comment */";
            var x = 1;
            """;

        var counts = LineCounter.Count(source, Lang(".cs"));

        Assert.Equal(new LineCounts(3, 0, 0), counts);
    }

    [Fact]
    public void EscapedQuote_DoesNotCloseString()
    {
        var counts = LineCounter.Count("var s = \"a \\\" // b\";\n// real", Lang(".cs"));

        Assert.Equal(new LineCounts(1, 1, 0), counts);
    }

    [Fact]
    public void CodeAfterBlockCommentOnSameLine_CountsAsCode()
    {
        var counts = LineCounter.Count("/* a\n b */ int x;\n/* c */", Lang(".c"));

        Assert.Equal(new LineCounts(1, 2, 0), counts);
    }

    [Fact]
    public void Python_UsesHashComments()
    {
        const string source = "# comment\nprint('# not a comment')\n\n    # indented\nx = 1  # trailing\n";

        var counts = LineCounter.Count(source, Lang(".py"));

        Assert.Equal(new LineCounts(2, 2, 1), counts);
    }

    [Fact]
    public void Html_HandlesMultiLineComments()
    {
        const string source = "<!-- one\n two -->\n<p>Hi</p>\n<!-- x --><b>y</b>\n";

        var counts = LineCounter.Count(source, Lang(".html"));

        Assert.Equal(new LineCounts(2, 2, 0), counts);
    }

    [Fact]
    public void BlankLinesInsideBlockComment_CountAsBlank()
    {
        var counts = LineCounter.Count("/*\n\n*/", Lang(".js"));

        Assert.Equal(new LineCounts(0, 2, 1), counts);
    }

    [Theory]
    [InlineData("a/b/Program.cs", "C#")]
    [InlineData("script.PY", "Python")]
    [InlineData("index.tsx", "TypeScript")]
    [InlineData("run.sh", "Shell")]
    public void Language_IsDetectedByExtension(string path, string expected)
    {
        Assert.Equal(expected, Language.FromPath(path)?.Name);
    }

    [Fact]
    public void UnknownExtension_ReturnsNull()
    {
        Assert.Null(Language.FromPath("photo.png"));
        Assert.Null(Language.FromPath("Makefile"));
    }

    [Fact]
    public void AtLeastTwentyFiveLanguagesAreKnown()
    {
        Assert.True(Language.ByExtension.Values.Select(l => l.Name).Distinct().Count() >= 25);
    }
}
