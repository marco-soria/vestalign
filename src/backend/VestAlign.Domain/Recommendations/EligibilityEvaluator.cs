using VestAlign.Domain.Catalog;
using VestAlign.Domain.Suitability;
using static VestAlign.Domain.Recommendations.RecommendationReasonCodes;

namespace VestAlign.Domain.Recommendations;

/// <summary>Whether one instrument passed every rule, and every rule's outcome either way.</summary>
public sealed record InstrumentOutcome(string Ticker, bool Eligible, IReadOnlyList<Reason> Reasons);

/// <summary>
/// Baseline 5.1: the risk level within the profile's maximum, and the horizon class's minimum horizon within the band's
/// lower bound or, for target-date funds, the years to the target year inside the band.
/// </summary>
public static class EligibilityEvaluator
{
    /// <summary>One outcome per instrument, ordered by ticker. Pass active instruments only: inactive ones are not evaluated.</summary>
    public static IReadOnlyList<InstrumentOutcome> Evaluate(
        int maxRiskLevel, HorizonBand band, CatalogPolicy policy, int evaluationYear, IEnumerable<InstrumentSnapshot> instruments)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(instruments);
        return [.. instruments
            .OrderBy(i => i.Ticker, StringComparer.Ordinal)
            .Select(i => Evaluate(maxRiskLevel, band, policy, evaluationYear, i))];
    }

    private static InstrumentOutcome Evaluate(int maxRiskLevel, HorizonBand band, CatalogPolicy policy, int year, InstrumentSnapshot instrument)
    {
        var riskPasses = instrument.RiskLevel <= maxRiskLevel;
        var risk = Reason.Of(riskPasses ? RiskWithinProfile : RiskAboveProfile, ("risk", instrument.RiskLevel), ("max", maxRiskLevel));

        bool horizonPasses;
        Reason horizon;
        if (instrument.HorizonClass == HorizonClass.TargetDate)
        {
            // The catalog requires a target year for target-date funds; a missing one is a programming fault.
            var yearsToTarget = instrument.TargetYear!.Value - year;
            horizonPasses = yearsToTarget >= band.LowerBoundYears && (band.UpperBoundYears is not { } upper || yearsToTarget <= upper);
            horizon = Reason.Of(
                horizonPasses ? TargetDateInWindow : TargetDateOutsideWindow, ("yearsToTarget", yearsToTarget), ("band", new BandValue(band)));
        }
        else
        {
            var minYears = policy.MinimumHorizonYears(instrument.HorizonClass)
                ?? throw new InvalidOperationException("Only target-date funds have no minimum horizon.");
            horizonPasses = minYears <= band.LowerBoundYears;
            horizon = Reason.Of(
                horizonPasses ? HorizonCovered : HorizonTooShort, ("minYears", minYears), ("bandLowerBound", band.LowerBoundYears));
        }

        return new InstrumentOutcome(instrument.Ticker, riskPasses && horizonPasses, [risk, horizon]);
    }

    /// <summary>Formats a band as its option code (<c>Y3_5</c>).</summary>
    private readonly record struct BandValue(HorizonBand Band) : IFormattable
    {
        public string ToString(string? format, IFormatProvider? formatProvider) => Band.ToString();
    }
}
