using System.Reflection;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Catalog;

namespace VestAlign.Application.UnitTests.Features.Recommendations;

/// <summary>
/// Golden prompt (ADR-0010): fixed instructions and the fixed description of a key chosen by an enum, and on a retry
/// fixed notes chosen by rule codes; no profile and no user data can reach it. A wording change raises
/// <see cref="ContextPrompt.Version"/> and these strings change with it.
/// </summary>
public sealed class ContextPromptTests
{
    private static readonly ContextParagraphValidator Validator = new([], []);

    [Fact]
    public void Version_IsFour() => Assert.Equal(4, ContextPrompt.Version);

    [Theory]
    [InlineData(AssetClass.Cash, "Kind of fund: money market funds, which hold very short-term, high-quality debt.")]
    [InlineData(AssetClass.FixedIncome, "Kind of fund: bond funds, which hold government and corporate bonds.")]
    [InlineData(AssetClass.MultiAsset, "Kind of fund: funds that hold a mix of stock funds and bond funds in set proportions.")]
    [InlineData(AssetClass.Equity, "Kind of fund: stock funds, which hold shares of many companies.")]
    [InlineData(null,
        "Kind of fund: no fund stands out as the closest match, because the eligible funds hold cash or short-term bonds and state no stock share, so there is no stock-and-bond mix to compare with a target.")]
    public void Input_IsTheFixedDescriptionOfTheKey(AssetClass? assetClass, string expected) =>
        Assert.Equal(expected, ContextPrompt.Input(new ContextKey(assetClass)));

    [Fact]
    public void Input_EveryKey_IsDistinctAndNamesNoProfile()
    {
        var inputs = ContextKeys.All.Select(ContextPrompt.Input).ToList();
        string[] profileWords = ["conservative", "moderate", "balanced", "aggressive", "profile"];

        Assert.Equal(inputs.Count, inputs.Distinct(StringComparer.Ordinal).Count());
        Assert.All(inputs, input => Assert.DoesNotContain(profileWords, word => input.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void Descriptions_EveryKey_ContainNoWordTheValidatorRejects()
    {
        // Length and sentence count are rules of a whole paragraph, not of a phrase.
        string[] paragraphRules = [ContextRules.Length, ContextRules.SentenceCount];
        string[] descriptions = [.. ContextPrompt.AssetClassDescriptions.Values, ContextPrompt.NoPrimaryDescription];

        Assert.Equal(Enum.GetValues<AssetClass>().Order(), ContextPrompt.AssetClassDescriptions.Keys.Order());
        Assert.All(descriptions, description => Assert.Empty(Validator.Validate(description).Except(paragraphRules)));
    }

    [Fact]
    public void Retry_AddsOneFixedNotePerBrokenRuleInOrder()
    {
        var key = new ContextKey(AssetClass.Cash);

        Assert.Equal(
            "Kind of fund: money market funds, which hold very short-term, high-quality debt. " +
            "The previous answer used a profile label; avoid it. The previous answer used an advice word; describe without advising or saying who it suits.",
            ContextPrompt.Retry(key, [ContextRules.ProfileWord, ContextRules.AdviceWord]));
    }

    [Fact]
    public void RetryNotes_CoverEveryRuleCode_AndNeverCarryText()
    {
        var codes = typeof(ContextRules).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (string)f.GetValue(null)!).ToList();

        Assert.Equal(codes.Order(StringComparer.Ordinal), ContextPrompt.RetryNotes.Keys.Order(StringComparer.Ordinal));
        Assert.All(ContextPrompt.RetryNotes.Values, note => Assert.StartsWith("The previous answer ", note, StringComparison.Ordinal));
    }

    [Fact]
    public void Temperatures_RiseOverTheThreeAttempts() => Assert.Equal([0.2f, 0.5f, 0.8f], ContextPrompt.Temperatures);

    [Fact]
    public void Instructions_AreFixedAndStateEveryRule()
    {
        Assert.StartsWith("You write one short educational paragraph for an investment learning app.", ContextPrompt.Instructions, StringComparison.Ordinal);
        Assert.EndsWith("Answer with the paragraph only.", ContextPrompt.Instructions, StringComparison.Ordinal);
        Assert.Contains("why the time horizon matters for it", ContextPrompt.Instructions, StringComparison.Ordinal);
        Assert.Contains("third person", ContextPrompt.Instructions, StringComparison.Ordinal);
        Assert.Contains("Describe the fund type only; never mention investors, people, or who it suits.", ContextPrompt.Instructions, StringComparison.Ordinal);
        // The validator cannot check facts: nothing in the prompt says how inflation acts over time (owner review).
        Assert.DoesNotContain("inflation", ContextPrompt.Instructions + string.Concat(ContextKeys.All.Select(ContextPrompt.Input)), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("2 to 4 sentences and 200 to 700 characters", ContextPrompt.Instructions, StringComparison.Ordinal);
        Assert.DoesNotContain("{", ContextPrompt.Instructions, StringComparison.Ordinal);
    }
}
