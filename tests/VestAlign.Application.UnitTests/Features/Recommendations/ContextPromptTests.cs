using System.Reflection;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.UnitTests.Features.Recommendations;

/// <summary>
/// Golden prompt (ADR-0010): fixed instructions, a fixed profile description and an asset-class label chosen by enums,
/// and on a retry fixed notes chosen by rule codes; no user data can reach it. A wording change raises
/// <see cref="ContextPrompt.Version"/> and these strings change with it.
/// </summary>
public sealed class ContextPromptTests
{
    private static readonly ContextParagraphValidator Validator = new([], []);

    [Fact]
    public void Version_IsTwo() => Assert.Equal(2, ContextPrompt.Version);

    [Theory]
    [InlineData(ProfileLevel.Balanced, AssetClass.Equity,
        "Investor profile: a profile that accepts noticeable ups and downs in value in exchange for more growth. Asset class of the closest matching fund: Equity.")]
    [InlineData(ProfileLevel.AggressiveGrowth, AssetClass.FixedIncome,
        "Investor profile: a profile that accepts large ups and downs in value in pursuit of long-term growth. Asset class of the closest matching fund: Fixed income.")]
    [InlineData(ProfileLevel.Conservative, AssetClass.MultiAsset,
        "Investor profile: a profile that accepts only small ups and downs in value. Asset class of the closest matching fund: Multi-asset.")]
    [InlineData(ProfileLevel.Moderate, null,
        "Investor profile: a profile that accepts some ups and downs in value. No fund was close enough to be the closest match.")]
    public void Input_IsTheDescriptionAndTheLabelInAFixedSentence(ProfileLevel profile, AssetClass? assetClass, string expected) =>
        Assert.Equal(expected, ContextPrompt.Input(new ContextKey(profile, assetClass)));

    [Fact]
    public void Input_EveryKey_IsDistinctAndOnlyFixedParts()
    {
        var inputs = ContextKeys.All.Select(ContextPrompt.Input).ToList();

        Assert.Equal(inputs.Count, inputs.Distinct(StringComparer.Ordinal).Count());
        var frames = ContextKeys.All.Select(k =>
        {
            var input = ContextPrompt.Input(k).Replace(ContextPrompt.ProfileDescriptions[k.Profile], "{p}", StringComparison.Ordinal);
            return k.AssetClass is { } a ? input.Replace(ContextPrompt.AssetClassLabels[a], "{a}", StringComparison.Ordinal) : input;
        }).Distinct(StringComparer.Ordinal).ToList();
        Assert.Equal(
            ["Investor profile: {p}. Asset class of the closest matching fund: {a}.", "Investor profile: {p}. No fund was close enough to be the closest match."],
            frames.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Input_NeverContainsAProfileName()
    {
        string[] names = ["Conservative", "Moderate", "Balanced", "Aggressive"];

        Assert.All(ContextKeys.All.Select(ContextPrompt.Input), input =>
            Assert.DoesNotContain(names, name => input.Contains(name, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void ProfileDescriptions_EveryProfile_ContainNoWordTheValidatorRejects()
    {
        // Length and sentence count are rules of a whole paragraph, not of a phrase.
        string[] paragraphRules = [ContextRules.Length, ContextRules.SentenceCount];

        Assert.Equal(Enum.GetValues<ProfileLevel>().Order(), ContextPrompt.ProfileDescriptions.Keys.Order());
        Assert.All(ContextPrompt.ProfileDescriptions.Values, description =>
            Assert.Empty(Validator.Validate(description).Except(paragraphRules)));
    }

    [Fact]
    public void Retry_AddsOneFixedNotePerBrokenRuleInOrder()
    {
        var key = new ContextKey(ProfileLevel.Moderate, AssetClass.Cash);

        Assert.Equal(
            "Investor profile: a profile that accepts some ups and downs in value. Asset class of the closest matching fund: Cash. " +
            "The previous answer used a profile label; avoid it. The previous answer used an advice word; describe without advising.",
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
        Assert.Contains("in the third person", ContextPrompt.Instructions, StringComparison.Ordinal);
        Assert.Contains("2 to 4 sentences and 200 to 700 characters", ContextPrompt.Instructions, StringComparison.Ordinal);
        Assert.DoesNotContain("{", ContextPrompt.Instructions, StringComparison.Ordinal);
    }

    [Fact]
    public void AssetClassLabels_EqualTheSpaLabels()
    {
        var labels = File.ReadAllText(Path.Combine(
            TemplateNarratorTests.RepositoryRoot(), "src", "frontend", "vestalign-web", "src", "app", "core", "catalog", "labels.ts"));

        Assert.Equal(
            TemplateNarratorTests.TsTable(labels, "ASSET_CLASS_LABEL"),
            ContextPrompt.AssetClassLabels.ToDictionary(p => p.Key.ToString(), p => p.Value, StringComparer.Ordinal));
    }
}
