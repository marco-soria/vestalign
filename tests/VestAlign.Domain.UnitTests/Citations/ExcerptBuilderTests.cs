using VestAlign.Domain.Citations;

namespace VestAlign.Domain.UnitTests.Citations;

public sealed class ExcerptBuilderTests
{
    private const int Limit = 500;
    private const int MinimumSentenceKeep = 200;

    [Fact]
    public void Build_ShorterThanLimit_KeepsWholeText()
    {
        var excerpt = Build("The fund seeks growth. It invests in stocks.");

        Assert.Equal(new Excerpt("The fund seeks growth. It invests in stocks.", false), excerpt);
    }

    [Fact]
    public void Build_ExactlyAtLimit_KeepsWholeText()
    {
        var text = new string('a', 250) + " " + new string('b', 249);

        var excerpt = Build(text);

        Assert.Equal(new Excerpt(text, false), excerpt);
    }

    [Fact]
    public void Build_SentenceEndKeepsEnough_CutsAfterSentence()
    {
        var first = Words(300) + ".";
        var text = first + " " + Words(400);

        var excerpt = Build(text);

        Assert.Equal(new Excerpt(first + ExcerptBuilder.Ellipsis, true), excerpt);
    }

    [Theory]
    [InlineData('?')]
    [InlineData('!')]
    public void Build_QuestionOrExclamationEnd_CountsAsSentenceEnd(char end)
    {
        var first = Words(300) + end;

        var excerpt = Build(first + " " + Words(400));

        Assert.Equal(first + ExcerptBuilder.Ellipsis, excerpt.Text);
    }

    [Fact]
    public void Build_SentenceEndTooEarly_CutsAtLastSpaceBeforeLimit()
    {
        var text = Words(150) + ". " + Words(600);

        var excerpt = Build(text);

        var cut = text.LastIndexOf(' ', Limit);
        Assert.Equal(new Excerpt(text[..cut] + ExcerptBuilder.Ellipsis, true), excerpt);
        Assert.True(cut > 200);
    }

    [Fact]
    public void Build_SpaceRightAfterLimit_KeepsLimitCharacters()
    {
        var text = new string('a', 200) + " " + new string('b', 299) + " tail";

        var excerpt = Build(text);

        Assert.Equal(new Excerpt(text[..Limit] + ExcerptBuilder.Ellipsis, true), excerpt);
    }

    [Fact]
    public void Build_SingleTokenLongerThanLimit_CutsAtLimit()
    {
        var excerpt = Build(new string('x', 600));

        Assert.Equal(new Excerpt(new string('x', Limit) + ExcerptBuilder.Ellipsis, true), excerpt);
    }

    [Fact]
    public void Build_SingleTokenWithSurrogatePairAtLimit_DoesNotSplitThePair()
    {
        // U+1D538 is two UTF-16 units; its high surrogate sits at index 499, the last one the limit keeps.
        var token = new string('x', Limit - 1) + "\U0001D538" + new string('x', 100);

        var excerpt = Build(token);

        Assert.Equal(new Excerpt(new string('x', Limit - 1) + ExcerptBuilder.Ellipsis, true), excerpt);
    }

    [Fact]
    public void Build_WhitespaceRuns_CollapsedAndTrimmed()
    {
        var excerpt = Build("  The fund\r\n seeks\t\tgrowth.\n\n");

        Assert.Equal(new Excerpt("The fund seeks growth.", false), excerpt);
    }

    [Fact]
    public void Build_HyphenEndingALine_JoinsTheWord()
    {
        var excerpt = Build("The fund invests in inter-\r\nnational stocks and long-term bonds.");

        Assert.Equal("The fund invests in international stocks and long-term bonds.", excerpt.Text);
    }

    [Fact]
    public void Build_HyphenFollowedBySpaceOnTheSameLine_KeepsIt()
    {
        Assert.Equal("small- and mid-cap stocks", Build("small- and mid-cap stocks").Text);
    }

    [Fact]
    public void Build_UnicodeText_KeptAsIs()
    {
        const string text = "Le fonds cherche une croissance à long terme — résumé, naïve façade, 日本株.";

        Assert.Equal(new Excerpt(text, false), Build(text));
    }

    [Theory]
    [InlineData(501)]
    [InlineData(550)]
    [InlineData(1_000)]
    [InlineData(5_000)]
    public void Build_LongText_AtMostLimitPlusEllipsis(int length)
    {
        var excerpt = Build(Words(length));

        Assert.True(excerpt.Truncated);
        Assert.True(excerpt.Text.Length <= Limit + 1);
    }

    private static Excerpt Build(string text) => ExcerptBuilder.Build(text, Limit, MinimumSentenceKeep);

    /// <summary>Synthetic four-letter words, cut to <paramref name="length"/> characters without a trailing space.</summary>
    private static string Words(int length) => string.Concat(Enumerable.Repeat("word ", (length / 5) + 2))[..length].TrimEnd();
}
