using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using static VestAlign.Domain.Recommendations.RecommendationReasonCodes;

namespace VestAlign.Domain.Recommendations;

/// <summary>
/// A recommended instrument, why it was picked and its prospectus citations (null until cited, and in recommendations
/// created before citations).
/// </summary>
public sealed record RankedInstrument(InstrumentSnapshot Instrument, IReadOnlyList<Reason> Reasons, IReadOnlyList<Citation>? Citations = null);

/// <summary>
/// The primary pick (null when no eligible instrument has an equity share), the ordered shortlist, and, by ticker, the
/// reason every other eligible instrument was not listed.
/// </summary>
public sealed record Ranking(RankedInstrument? Primary, IReadOnlyList<RankedInstrument> Shortlist, IReadOnlyDictionary<string, Reason> NotListed);

/// <summary>Baseline 5.2 (primary pick) and 5.3 (shortlist). Pass eligible instruments only.</summary>
public static class Ranker
{
    public const int ShortlistSize = 5;

    /// <summary>The primary pick's order criteria, as applied below; published by the methodology endpoint.</summary>
    public static IReadOnlyList<string> PrimaryOrder { get; } = ["EquityShareDistance", "ExpenseRatio", "Ticker"];

    /// <summary>The shortlist's order criteria, as applied below, before the one-per-category rule.</summary>
    public static IReadOnlyList<string> ShortlistOrder { get; } = ["DiversifiedFirst", "RiskDistance", "ExpenseRatio", "Ticker"];

    public static Ranking Rank(IEnumerable<InstrumentSnapshot> eligible, int maxRiskLevel, decimal targetEquityShare)
    {
        ArgumentNullException.ThrowIfNull(eligible);
        var candidates = eligible.ToList();

        var primary = candidates
            .Where(i => i.EquitySharePercent is not null)
            .OrderBy(i => Math.Abs(i.EquitySharePercent!.Value - targetEquityShare))
            .ThenBy(i => i.ExpenseRatioPercent)
            .ThenBy(i => i.Ticker, StringComparer.Ordinal)
            .FirstOrDefault();

        // The primary pick's category does not count against the one-per-category rule (Brief #14 decisions).
        var ordered = candidates
            .Where(i => !ReferenceEquals(i, primary))
            .OrderBy(i => i.HorizonClass == HorizonClass.ConcentratedEquity)
            .ThenBy(i => maxRiskLevel - i.RiskLevel)
            .ThenBy(i => i.ExpenseRatioPercent)
            .ThenBy(i => i.Ticker, StringComparer.Ordinal);

        var shortlist = new List<RankedInstrument>();
        var categories = new HashSet<string>(StringComparer.Ordinal);
        var notListed = new Dictionary<string, Reason>(StringComparer.Ordinal);
        foreach (var instrument in ordered)
        {
            if (categories.Contains(instrument.VanguardCategory))
            {
                notListed.Add(instrument.Ticker, Reason.Of(CategoryAlreadyRepresented));
            }
            else if (shortlist.Count == ShortlistSize)
            {
                notListed.Add(instrument.Ticker, Reason.Of(ShortlistFull));
            }
            else
            {
                categories.Add(instrument.VanguardCategory);
                shortlist.Add(new RankedInstrument(instrument, [
                    Reason.Of(instrument.HorizonClass == HorizonClass.ConcentratedEquity ? Concentrated : Diversified),
                    Reason.Of(RiskDistance, ("distance", maxRiskLevel - instrument.RiskLevel)),
                    Reason.Of(LowCost, ("expenseRatio", instrument.ExpenseRatioPercent)),
                ]));
            }
        }

        var primaryPick = primary is null
            ? null
            : new RankedInstrument(primary, [
                Reason.Of(EquityShareMatch, ("share", primary.EquitySharePercent!.Value), ("target", targetEquityShare)),
                Reason.Of(LowCost, ("expenseRatio", primary.ExpenseRatioPercent)),
            ]);
        return new Ranking(primaryPick, shortlist, notListed);
    }
}
