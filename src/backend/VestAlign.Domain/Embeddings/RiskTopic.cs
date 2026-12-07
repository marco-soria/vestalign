namespace VestAlign.Domain.Embeddings;

/// <summary>
/// A curated risk theme for "Explore by risk topic" (ADR-0009): a stable code, an English label for the UI and the query
/// text whose vector is precomputed offline. The query text is ours, never prospectus text.
/// </summary>
public sealed record RiskTopic(string Code, string Label, string QueryText);

/// <summary>A versioned list of risk topics; the seed names the version its topic vectors were computed for.</summary>
public sealed record RiskTopicSet(int Version, IReadOnlyList<RiskTopic> Topics);

/// <summary>Every risk topic list ever published. Add a version next to the others; never edit one.</summary>
public static class RiskTopics
{
    public static RiskTopicSet V1 { get; } = new(1,
    [
        new("InterestRate", "Interest rate risk",
            "Bond prices fall when interest rates rise; longer maturities are more sensitive to rate changes."),
        new("Credit", "Credit risk",
            "A bond issuer may fail to pay interest or principal on time, or its credit rating may be downgraded."),
        new("Inflation", "Inflation risk",
            "Rising prices reduce the real value of investment returns and of fixed income payments over time."),
        new("Currency", "Currency risk",
            "Changes in foreign exchange rates reduce the value of investments denominated in other currencies."),
        new("EmergingMarkets", "Emerging markets risk",
            "Investments in emerging market countries face political, economic and market instability and less liquid markets."),
        new("Concentration", "Concentration risk",
            "A fund that invests a large share of its assets in one industry, sector or few companies is hit harder by their declines."),
        new("StockMarketDeclines", "Stock market risk",
            "Stock prices overall may decline, sometimes sharply and for long periods, because stock markets move in cycles."),
        new("Liquidity", "Liquidity risk",
            "Some securities may be hard to sell quickly at a fair price, especially during market stress."),
    ]);

    public static RiskTopicSet Current => V1;

    /// <summary>The topic list with the given version, or null when none was published.</summary>
    public static RiskTopicSet? Find(int version) => version == V1.Version ? V1 : null;
}
