using VestAlign.Domain.Catalog;

namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The prompt of the offline context catalog tool (ADR-0010): fixed instructions, the fixed, factual description of a
/// key and, on a retry, fixed sentences naming the broken rules by code; nothing else. No profile reaches the model, so
/// it cannot tie a profile to holdings (ADR-0002). A wording change raises <see cref="Version"/>, and the catalog tests
/// then require a new, reviewed catalog.
/// </summary>
public static class ContextPrompt
{
    /// <summary>
    /// 3: the key is the asset class alone, with descriptions true for this catalog. 4: the fund type only, never
    /// investors or people (owner decisions, Brief #20).
    /// </summary>
    public const int Version = 4;

    /// <summary>The sampling temperature of each attempt: a retry is not a repeat of the same request.</summary>
    public static IReadOnlyList<float> Temperatures { get; } = [0.2f, 0.5f, 0.8f];

    /// <summary>The asset-class descriptions, fixed by the owner; none contains a word the validator rejects (a test).</summary>
    public static IReadOnlyDictionary<AssetClass, string> AssetClassDescriptions { get; } = new Dictionary<AssetClass, string>
    {
        [AssetClass.Cash] = "money market funds, which hold very short-term, high-quality debt",
        [AssetClass.FixedIncome] = "bond funds, which hold government and corporate bonds",
        [AssetClass.MultiAsset] = "funds that hold a mix of stock funds and bond funds in set proportions",
        [AssetClass.Equity] = "stock funds, which hold shares of many companies",
    };

    /// <summary>The description of the key without a primary pick, fixed by the owner.</summary>
    public const string NoPrimaryDescription =
        "the eligible funds hold cash or short-term bonds and state no stock share, so there is no stock-and-bond mix to " +
        "compare with a target";

    public const string Instructions =
        "You write one short educational paragraph for an investment learning app. You get a description of a kind of " +
        "fund. The paragraph explains, as general education, how this kind of fund tends to behave over time, its main " +
        "trade-off, and why the time horizon matters for it. It is neutral and written in the third person. It does not " +
        "address the reader and gives no instructions and no advice. Describe the fund type only; never mention " +
        "investors, people, or who it suits. " +
        "Rules: one paragraph of 2 to 4 sentences and 200 to 700 characters. No digits, no percentages, no fund names, " +
        "no tickers and no brand names. No profile labels and no risk levels: never the words conservative, moderate, " +
        "balanced, aggressive or risk level in any form. Never the words should, recommend, buy, sell, guarantee, " +
        "guaranteed, suitable, suitability, appropriate, ideal, aligns, attractive or prefer. Plain text only: no lists, headings, markdown, " +
        "quotes or links. Answer with the paragraph only.";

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
        [ContextRules.AdviceWord] = "The previous answer used an advice word; describe without advising or saying who it suits.",
        [ContextRules.AudienceWord] = "The previous answer mentioned investors; describe the fund type only.",
    };

    /// <summary>The input of one key: its fixed description in a fixed sentence.</summary>
    public static string Input(ContextKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return key.AssetClass is { } assetClass
            ? $"Kind of fund: {AssetClassDescriptions[assetClass]}."
            : $"Kind of fund: no fund stands out as the closest match, because {NoPrimaryDescription}.";
    }

    /// <summary>The input of a retry: <see cref="Input"/> and the notes of the rules the previous attempt broke.</summary>
    public static string Retry(ContextKey key, IReadOnlyList<string> brokenRules)
    {
        ArgumentNullException.ThrowIfNull(brokenRules);
        return string.Join(' ', [Input(key), .. brokenRules.Select(code => RetryNotes[code])]);
    }
}
