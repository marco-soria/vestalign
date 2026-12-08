using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.UnitTests.Features.Recommendations;

/// <summary>
/// Golden prompt (ADR-0010): fixed instructions plus two labels of enums; no user data can reach it. A wording change
/// raises <see cref="ContextPrompt.Version"/> and these strings change with it.
/// </summary>
public sealed class ContextPromptTests
{
    [Fact]
    public void Version_IsOne() => Assert.Equal(1, ContextPrompt.Version);

    [Theory]
    [InlineData(ProfileLevel.Balanced, AssetClass.Equity, "Risk profile: Balanced. Asset class of the closest matching fund: Equity.")]
    [InlineData(ProfileLevel.AggressiveGrowth, AssetClass.FixedIncome, "Risk profile: Aggressive growth. Asset class of the closest matching fund: Fixed income.")]
    [InlineData(ProfileLevel.Conservative, AssetClass.MultiAsset, "Risk profile: Conservative. Asset class of the closest matching fund: Multi-asset.")]
    [InlineData(ProfileLevel.Moderate, null, "Risk profile: Moderate. No fund was close enough to be the closest match.")]
    public void Input_IsTheTwoLabelsInAFixedSentence(ProfileLevel profile, AssetClass? assetClass, string expected) =>
        Assert.Equal(expected, ContextPrompt.Input(new ContextKey(profile, assetClass)));

    [Fact]
    public void Input_EveryKey_IsDistinctAndOnlyLabels()
    {
        var inputs = ContextKeys.All.Select(ContextPrompt.Input).ToList();

        Assert.Equal(inputs.Count, inputs.Distinct(StringComparer.Ordinal).Count());
        // The only variable parts are the two labels: removing them leaves one of the two fixed frames.
        var frames = ContextKeys.All.Select(k =>
        {
            var input = ContextPrompt.Input(k).Replace(NarrativeTemplates.V1.ProfileNames[k.Profile], "{p}", StringComparison.Ordinal);
            return k.AssetClass is { } a ? input.Replace(ContextPrompt.AssetClassLabels[a], "{a}", StringComparison.Ordinal) : input;
        }).Distinct(StringComparer.Ordinal).ToList();
        Assert.Equal(
            ["Risk profile: {p}. Asset class of the closest matching fund: {a}.", "Risk profile: {p}. No fund was close enough to be the closest match."],
            frames.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Instructions_AreFixedAndStateEveryRule()
    {
        Assert.StartsWith("You write one short educational paragraph for an investment learning app.", ContextPrompt.Instructions, StringComparison.Ordinal);
        Assert.EndsWith("Answer with the paragraph only.", ContextPrompt.Instructions, StringComparison.Ordinal);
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
