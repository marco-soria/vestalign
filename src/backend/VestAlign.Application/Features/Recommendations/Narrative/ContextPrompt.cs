using VestAlign.Domain.Catalog;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The prompt of the offline context catalog tool (ADR-0010): fixed instructions, a fixed profile description and the
/// asset-class label of a key, and on a retry fixed sentences naming the broken rules by code; nothing else. The profile
/// name is never in the input, because the paragraph must not contain it. A wording change raises
/// <see cref="Version"/>, and the catalog tests then require a new, reviewed catalog.
/// </summary>
public static class ContextPrompt
{
    /// <summary>2: profile descriptions instead of profile names, retries with notes (Brief #20, owner decision).</summary>
    public const int Version = 2;

    /// <summary>The sampling temperature of each attempt: a retry is not a repeat of the same request.</summary>
    public static IReadOnlyList<float> Temperatures { get; } = [0.2f, 0.5f, 0.8f];

    /// <summary>Fixed by the owner; none contains a word the validator rejects (checked by a test).</summary>
    public static IReadOnlyDictionary<ProfileLevel, string> ProfileDescriptions { get; } = new Dictionary<ProfileLevel, string>
    {
        [ProfileLevel.Conservative] = "a profile that accepts only small ups and downs in value",
        [ProfileLevel.Moderate] = "a profile that accepts some ups and downs in value",
        [ProfileLevel.Balanced] = "a profile that accepts noticeable ups and downs in value in exchange for more growth",
        [ProfileLevel.AggressiveGrowth] = "a profile that accepts large ups and downs in value in pursuit of long-term growth",
    };

    /// <summary>The SPA's <c>ASSET_CLASS_LABEL</c>, unchanged (checked by a test).</summary>
    public static IReadOnlyDictionary<AssetClass, string> AssetClassLabels { get; } = new Dictionary<AssetClass, string>
    {
        [AssetClass.Cash] = "Cash",
        [AssetClass.FixedIncome] = "Fixed income",
        [AssetClass.MultiAsset] = "Multi-asset",
        [AssetClass.Equity] = "Equity",
    };

    public const string Instructions =
        "You write one short educational paragraph for an investment learning app. You get a description of an " +
        "investor profile and the kind of asset held by the fund that matched it best. The paragraph describes, in " +
        "neutral words and in the third person, how much ups and downs in value such a profile usually accepts and what " +
        "that kind of asset usually does in such a portfolio: how its value tends to move and one trade-off it carries. " +
        "It describes; it does not address the reader, does not tell anyone what to do and gives no advice. " +
        "Rules: one paragraph of 2 to 4 sentences and 200 to 700 characters. No digits, no percentages, no fund names, " +
        "no tickers and no brand names. No profile labels and no risk levels: never the words conservative, moderate, " +
        "balanced, aggressive or risk level. Never the words should, recommend, buy, sell, guarantee or guaranteed. " +
        "Plain text only: no lists, headings, markdown, quotes or links. Answer with the paragraph only.";

    /// <summary>One fixed sentence per rule code; a retry names what the previous answer broke, never its text.</summary>
    public static IReadOnlyDictionary<string, string> RetryNotes { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [ContextRules.Empty] = "The previous answer was empty; write the paragraph.",
        [ContextRules.LineBreak] = "The previous answer had line breaks; write a single paragraph.",
        [ContextRules.SentenceCount] = "The previous answer did not have 2 to 4 sentences; adjust the number of sentences.",
        [ContextRules.Length] = "The previous answer was not 200 to 700 characters long; adjust its length.",
        [ContextRules.Digit] = "The previous answer used digits or a percent sign; write numbers out or leave them out.",
        [ContextRules.Ticker] = "The previous answer used a ticker; avoid it.",
        [ContextRules.FundName] = "The previous answer used a fund name; avoid it.",
        [ContextRules.Brand] = "The previous answer used a brand name; avoid it.",
        [ContextRules.ProfileWord] = "The previous answer used a profile label; avoid it.",
        [ContextRules.Markup] = "The previous answer used markup, symbols or a link; write plain text.",
        [ContextRules.AdviceWord] = "The previous answer used an advice word; describe without advising.",
    };

    /// <summary>The input of one key: the profile description and the asset-class label.</summary>
    public static string Input(ContextKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var profile = ProfileDescriptions[key.Profile];
        return key.AssetClass is { } assetClass
            ? $"Investor profile: {profile}. Asset class of the closest matching fund: {AssetClassLabels[assetClass]}."
            : $"Investor profile: {profile}. No fund was close enough to be the closest match.";
    }

    /// <summary>The input of a retry: <see cref="Input"/> and the notes of the rules the previous attempt broke.</summary>
    public static string Retry(ContextKey key, IReadOnlyList<string> brokenRules)
    {
        ArgumentNullException.ThrowIfNull(brokenRules);
        return string.Join(' ', [Input(key), .. brokenRules.Select(code => RetryNotes[code])]);
    }
}
