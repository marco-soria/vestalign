using VestAlign.Domain.Catalog;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;
using static VestAlign.Domain.Recommendations.RecommendationReasonCodes;

namespace VestAlign.Domain.UnitTests.Recommendations;

public sealed class EligibilityEvaluatorTests
{
    private static InstrumentOutcome EvaluateOne(InstrumentSnapshot instrument, int maxRisk = 4, HorizonBand band = HorizonBand.Y6_10, int year = 2026) =>
        EligibilityEvaluator.Evaluate(maxRisk, band, CatalogPolicies.V1, year, [instrument]).Single();

    [Theory]
    [InlineData(3, 4, true, RiskWithinProfile)]
    [InlineData(4, 4, true, RiskWithinProfile)]
    [InlineData(5, 4, false, RiskAboveProfile)]
    public void Evaluate_RiskAgainstMaximum_RecordsRiskRule(int risk, int max, bool eligible, string code)
    {
        var outcome = EvaluateOne(TestSnapshots.Create("VTI", risk: risk), maxRisk: max);

        Assert.Equal(eligible, outcome.Eligible);
        Assert.Equal(Reason.Of(code, ("risk", risk), ("max", max)), outcome.Reasons[0]);
    }

    [Theory]
    [InlineData(HorizonClass.Cash, HorizonBand.LT1, true)] // 0 <= 0
    [InlineData(HorizonClass.ShortTermBond, HorizonBand.LT1, false)] // 1 > 0
    [InlineData(HorizonClass.ShortTermBond, HorizonBand.Y1_2, true)] // 1 <= 1, at the boundary
    [InlineData(HorizonClass.CoreBond, HorizonBand.Y1_2, false)] // 3 > 1
    [InlineData(HorizonClass.CoreBond, HorizonBand.Y3_5, true)] // 3 <= 3
    [InlineData(HorizonClass.BroadEquity, HorizonBand.Y3_5, false)] // 5 > 3
    [InlineData(HorizonClass.BroadEquity, HorizonBand.Y6_10, true)] // 5 <= 6
    [InlineData(HorizonClass.ConcentratedEquity, HorizonBand.Y6_10, false)] // 7 > 6
    [InlineData(HorizonClass.ConcentratedEquity, HorizonBand.Y11_20, true)] // 7 <= 11
    public void Evaluate_HorizonClassAgainstBand_RecordsHorizonRule(HorizonClass horizonClass, HorizonBand band, bool eligible)
    {
        var outcome = EvaluateOne(TestSnapshots.Create("VTI", horizonClass, risk: 1), band: band);

        var minYears = CatalogPolicies.V1.MinimumHorizonYears(horizonClass)!.Value;
        Assert.Equal(eligible, outcome.Eligible);
        Assert.Equal(
            Reason.Of(eligible ? HorizonCovered : HorizonTooShort, ("minYears", minYears), ("bandLowerBound", band.LowerBoundYears)),
            outcome.Reasons[1]);
    }

    [Theory]
    [InlineData(2030, HorizonBand.Y3_5, 2026, true, 4)] // VTHRX
    [InlineData(2030, HorizonBand.Y3_5, 2027, true, 3)] // lower edge
    [InlineData(2030, HorizonBand.Y3_5, 2025, true, 5)] // upper edge
    [InlineData(2030, HorizonBand.Y3_5, 2024, false, 6)] // above the band
    [InlineData(2030, HorizonBand.Y3_5, 2028, false, 2)] // below the band
    [InlineData(2030, HorizonBand.Y3_5, 2029, false, 1)]
    [InlineData(2040, HorizonBand.Y11_20, 2026, true, 14)] // VFORX
    [InlineData(2050, HorizonBand.GT20, 2026, true, 24)] // VFIFX
    [InlineData(2060, HorizonBand.GT20, 2026, true, 34)] // VTTSX: GT20 has no upper bound
    [InlineData(2047, HorizonBand.GT20, 2026, true, 21)] // GT20 lower edge
    [InlineData(2046, HorizonBand.GT20, 2026, false, 20)]
    [InlineData(2026, HorizonBand.LT1, 2026, true, 0)]
    public void Evaluate_TargetDateFund_UsesTargetYearWindow(int targetYear, HorizonBand band, int year, bool eligible, int yearsToTarget)
    {
        var outcome = EvaluateOne(TestSnapshots.Create("VTHRX", HorizonClass.TargetDate, risk: 3, targetYear: targetYear), band: band, year: year);

        Assert.Equal(eligible, outcome.Eligible);
        Assert.Equal(
            Reason.Of(eligible ? TargetDateInWindow : TargetDateOutsideWindow, ("yearsToTarget", yearsToTarget), ("band", new BandText(band))),
            outcome.Reasons[1]);
    }

    [Theory]
    [InlineData(2026, true)]
    [InlineData(2027, true)]
    [InlineData(2029, false)]
    public void Evaluate_SeedVthrxInBandThreeToFive_FollowsTheClock(int year, bool eligible)
    {
        var outcome = EvaluateOne(TestSnapshots.SeedTicker("VTHRX"), maxRisk: 3, band: HorizonBand.Y3_5, year: year);

        Assert.Equal(eligible, outcome.Eligible);
    }

    [Theory]
    [InlineData("VFORX", HorizonBand.Y11_20)]
    [InlineData("VFIFX", HorizonBand.GT20)]
    [InlineData("VTTSX", HorizonBand.GT20)]
    public void Evaluate_SeedTargetDateFundInItsBand_IsEligible(string ticker, HorizonBand band)
    {
        Assert.True(EvaluateOne(TestSnapshots.SeedTicker(ticker), maxRisk: 5, band: band).Eligible);
    }

    [Fact]
    public void Evaluate_BothRulesFail_RecordsBothAndIsIneligible()
    {
        var outcome = EvaluateOne(TestSnapshots.Create("VGT", HorizonClass.ConcentratedEquity, risk: 5), maxRisk: 2, band: HorizonBand.Y1_2);

        Assert.False(outcome.Eligible);
        Assert.Equal([RiskAboveProfile, HorizonTooShort], outcome.Reasons.Select(r => r.Code));
    }

    [Fact]
    public void Evaluate_UnorderedInput_ReturnsOutcomesByTicker()
    {
        var outcomes = EligibilityEvaluator.Evaluate(
            4, HorizonBand.Y6_10, CatalogPolicies.V1, 2026, [TestSnapshots.Create("VUG"), TestSnapshots.Create("BND"), TestSnapshots.Create("VOO")]);

        Assert.Equal(["BND", "VOO", "VUG"], outcomes.Select(o => o.Ticker));
    }

    private readonly record struct BandText(HorizonBand Band) : IFormattable
    {
        public string ToString(string? format, IFormatProvider? formatProvider) => Band.ToString();
    }
}
