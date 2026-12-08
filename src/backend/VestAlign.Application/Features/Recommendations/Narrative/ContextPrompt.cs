using VestAlign.Domain.Catalog;

namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The prompt of the offline context catalog tool (ADR-0010): fixed instructions and the two labels of a key, nothing
/// else. A wording change raises <see cref="Version"/>, and the catalog tests then require a new, reviewed catalog.
/// </summary>
public static class ContextPrompt
{
    public const int Version = 1;

    /// <summary>The SPA's <c>ASSET_CLASS_LABEL</c>, unchanged (checked by a test).</summary>
    public static IReadOnlyDictionary<AssetClass, string> AssetClassLabels { get; } = new Dictionary<AssetClass, string>
    {
        [AssetClass.Cash] = "Cash",
        [AssetClass.FixedIncome] = "Fixed income",
        [AssetClass.MultiAsset] = "Multi-asset",
        [AssetClass.Equity] = "Equity",
    };

    public const string Instructions =
        "You write one short educational paragraph for an investment learning app. The reader answered a questionnaire " +
        "that gave them a risk profile, and the app matched that profile against a list of funds. Explain in plain, " +
        "neutral words what the given profile usually means for how much ups and downs a portfolio can take, and what " +
        "the given kind of asset usually does in such a portfolio: how its value tends to move and one trade-off to keep " +
        "in mind. Rules: write one paragraph of 2 to 4 sentences and 200 to 700 characters. Do not use digits, " +
        "percentages, fund names, tickers or brand names. Do not name the profile and do not use the words " +
        "conservative, moderate, balanced, aggressive or risk level. Do not give advice: never use the words should, " +
        "recommend, buy, sell, guarantee or guaranteed. Plain text only: no lists, headings, markdown, quotes or links. " +
        "Answer with the paragraph only.";

    /// <summary>The input of one key: the profile name and the asset-class label in words.</summary>
    public static string Input(ContextKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var profile = NarrativeTemplates.V1.ProfileNames[key.Profile];
        return key.AssetClass is { } assetClass
            ? $"Risk profile: {profile}. Asset class of the closest matching fund: {AssetClassLabels[assetClass]}."
            : $"Risk profile: {profile}. No fund was close enough to be the closest match.";
    }
}
