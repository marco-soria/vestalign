using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Infrastructure.Catalog;
using VestAlign.Infrastructure.Narrative;

namespace VestAlign.Infrastructure.UnitTests.Narrative;

/// <summary>
/// The output rules of ADR-0010, over the validator the Api and the tool use: fund names and tickers come from the
/// newest embedded instrument manifest, never from a hand list. Each rule rejects a crafted example.
/// </summary>
public sealed class ContextParagraphValidatorTests
{
    // Three sentences, about 330 characters, none of the forbidden words; "total" and "index" are ordinary words here.
    private const string Good =
        "A portfolio built for steady growth usually accepts some ups and downs along the way. Shares of companies " +
        "tend to move more than other assets, and a broad index of them spreads that movement across many firms. " +
        "The trade-off is that the total value can fall for a while before it recovers, so time matters more than timing.";

    private static readonly ContextParagraphValidator Validator = EmbeddedContextCatalog.CreateValidator();
    private static readonly Application.Features.Catalog.ImportCatalog.ManifestInstrument Instrument =
        new EmbeddedCatalogManifestSource().Load().Instruments.First(i => i.Ticker == "BSV");

    [Fact]
    public void Validate_GoodParagraph_WithOrdinaryWordsTotalAndIndex_Passes() => Assert.Empty(Validator.Validate(Good));

    [Theory]
    [InlineData(null, ContextRules.Empty)]
    [InlineData("   ", ContextRules.Empty)]
    public void Validate_NoText_IsEmpty(string? text, string rule) => Assert.Equal([rule], Validator.Validate(text));

    public static TheoryData<string, string> BrokenRules => new()
    {
        { Good.Replace(". Shares", ".\nShares", StringComparison.Ordinal), ContextRules.LineBreak },
        { Good.Replace(". Shares", ".\r\nShares", StringComparison.Ordinal), ContextRules.LineBreak },
        { "A single sentence that is long enough to pass the length rule on its own, because it keeps going and going with plain words about how prices of shares move up and down over the years and how a long wait can smooth some of that movement out for a patient owner of them", ContextRules.SentenceCount },
        { $"{Good} One more sentence here. And a fifth one.", ContextRules.SentenceCount },
        { "Too short. Really.", ContextRules.Length },
        { Good + " " + new string('a', 400) + ".", ContextRules.Length },
        { Good.Replace("some ups", "2 ups", StringComparison.Ordinal), ContextRules.Digit },
        { Good.Replace("some ups", "big% ups", StringComparison.Ordinal), ContextRules.Digit },
        { Good.Replace("a broad index", "a broad BSV", StringComparison.Ordinal), ContextRules.Ticker },
        { Good.Replace("a broad index", $"the {Instrument.Name.ToUpperInvariant()}", StringComparison.Ordinal), ContextRules.FundName },
        { Good.Replace("a broad index", "a vanguard index", StringComparison.Ordinal), ContextRules.Brand },
        { Good.Replace("steady growth", "balanced growth", StringComparison.Ordinal), ContextRules.ProfileWord },
        { Good.Replace("steady growth", "Conservative growth", StringComparison.Ordinal), ContextRules.ProfileWord },
        { Good.Replace("steady growth", "moderate growth", StringComparison.Ordinal), ContextRules.ProfileWord },
        { Good.Replace("steady growth", "aggressive growth", StringComparison.Ordinal), ContextRules.ProfileWord },
        { Good.Replace("some ups", "a higher Risk Level of ups", StringComparison.Ordinal), ContextRules.ProfileWord },
        { Good.Replace("steady growth", "moderately steady growth", StringComparison.Ordinal), ContextRules.ProfileWord },
        { Good.Replace("steady growth", "conservatively managed growth", StringComparison.Ordinal), ContextRules.ProfileWord },
        { Good.Replace("steady growth", "aggressively pursued growth", StringComparison.Ordinal), ContextRules.ProfileWord },
        { Good.Replace("steady growth", "Moderation-minded growth", StringComparison.Ordinal), ContextRules.ProfileWord },
        { Good.Replace("Shares of", "*Shares* of", StringComparison.Ordinal), ContextRules.Markup },
        { Good.Replace("Shares of", "<b>Shares</b> of", StringComparison.Ordinal), ContextRules.Markup },
        { Good.Replace("Shares of", "# Shares of", StringComparison.Ordinal), ContextRules.Markup },
        { Good.Replace("Shares of", "`Shares` of", StringComparison.Ordinal), ContextRules.Markup },
        { Good.Replace("Shares of", "[Shares] of", StringComparison.Ordinal), ContextRules.Markup },
        { Good.Replace("a broad index", "a broad HTTPS site", StringComparison.Ordinal), ContextRules.Markup },
        { Good.Replace("usually accepts", "should accept", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "Recommend accepting", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "can buy", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "can SELL", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "is a guarantee of", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "is guaranteed", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "is suitable and accepts", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "has a Suitability that accepts", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "is appropriate and accepts", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "is ideal and accepts", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "aligns with and accepts", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "is attractive and accepts", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "may prefer to accept", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "Prefers to accept", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("usually accepts", "is preferred and accepts", StringComparison.Ordinal), ContextRules.AdviceWord },
        { Good.Replace("A portfolio built", "An investor portfolio built", StringComparison.Ordinal), ContextRules.AudienceWord },
        { Good.Replace("A portfolio built", "INVESTORS hold a portfolio built", StringComparison.Ordinal), ContextRules.AudienceWord },
    };

    [Theory]
    [MemberData(nameof(BrokenRules))]
    public void Validate_BrokenRule_ReportsItsCode(string text, string rule) => Assert.Contains(rule, Validator.Validate(text));

    [Theory]
    // Tickers are case-sensitive whole words: lower-case or inside a longer word is ordinary text.
    [InlineData("a broad bsv")]
    [InlineData("a broad BSVX")]
    // Fund names are full names: their single words are ordinary text.
    [InlineData("a short-term bond")]
    // Advice and profile words are whole words: longer words that contain them pass.
    [InlineData("a buyer's broad")]
    // "investor" is a whole word: "investment" is ordinary text; "preference" is not "prefer".
    [InlineData("an investment in a broad")]
    [InlineData("a preference for a broad")]
    [InlineData("an unbalanced broad")]
    // "balanced" is a whole word: "balance" and "balances" are ordinary text.
    [InlineData("a balance of the broad")]
    [InlineData("a broad mix that balances")]
    public void Validate_WordsThatOnlyResembleForbiddenOnes_Pass(string replacement) =>
        Assert.Empty(Validator.Validate(Good.Replace("a broad index", replacement, StringComparison.Ordinal)));
}
