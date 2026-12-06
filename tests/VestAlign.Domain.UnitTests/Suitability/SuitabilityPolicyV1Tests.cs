using VestAlign.Domain.Suitability;

namespace VestAlign.Domain.UnitTests.Suitability;

/// <summary>
/// Snapshot of policy v1 (baseline 3.1, 3.2). Old assessments must stay reproducible: if one of these tests fails,
/// add a new policy version instead of editing v1.
/// </summary>
public sealed class SuitabilityPolicyV1Tests
{
    private static readonly SuitabilityPolicy V1 = SuitabilityPolicies.V1;

    [Fact]
    public void V1_VersionIs1()
    {
        Assert.Equal(1, V1.Version);
    }

    [Fact]
    public void V1_QuestionsOptionsAndPoints_MatchBaseline()
    {
        string[] expected =
        [
            "Capacity C1_HORIZON LT1=0 Y1_2=1 Y3_5=2 Y6_10=3 Y11_20=4 GT20=4",
            "Capacity C2_EMERGENCY_FUND NONE=0 LT3=1 M3_6=3 GT6=4",
            "Capacity C3_SHARE_OF_ASSETS GT75=0 P50_75=1 P25_50=3 LT25=4",
            "Capacity C4_INCOME_STABILITY NONE_OR_UNCERTAIN=0 VARIABLE=1 STABLE=3 VERY_STABLE=4",
            "Capacity C5_LIQUIDITY_NEED MORE_THAN_HALF=0 LESS_THAN_HALF=2 NO=4",
            "Tolerance T1_DRAWDOWN_REACTION SELL_ALL=0 SELL_SOME=1 HOLD=3 BUY_MORE=4",
            "Tolerance T2_PRIMARY_GOAL PRESERVE=0 INCOME=1 GROWTH_AND_INCOME=3 LONG_TERM_GROWTH=4",
            "Tolerance T3_RANGE_CHOICE A=0 B=1 C=3 D=4",
            "Tolerance T4_LOSS_EXPERIENCE NEVER_INVESTED=0 NO_SUCH_FALL=1 YES_SOLD=1 YES_HELD=4",
            "Tolerance T5_KNOWLEDGE NONE=0 BASIC=1 GOOD=3 ADVANCED=4",
        ];

        var actual = V1.Questions.Select(q =>
            $"{q.Axis} {q.Code} {string.Join(' ', q.Options.Select(o => $"{o.Code}={o.Points}"))}");

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void V1_LevelBands_MatchBaseline()
    {
        Assert.Equal(
            [
                new LevelBand(0, 24, ProfileLevel.Conservative),
                new LevelBand(25, 49, ProfileLevel.Moderate),
                new LevelBand(50, 74, ProfileLevel.Balanced),
                new LevelBand(75, 100, ProfileLevel.AggressiveGrowth),
            ],
            V1.LevelBands);
    }

    [Fact]
    public void V1_Caps_MatchBaselineInTableOrder()
    {
        string[] expected =
        [
            "Cap.HorizonUnderOneYear C1_HORIZON=LT1 Conservative",
            "Cap.HorizonUnderThreeYears C1_HORIZON=Y1_2 Moderate",
            "Cap.HorizonUnderSixYears C1_HORIZON=Y3_5 Balanced",
            "Cap.NoEmergencyFund C2_EMERGENCY_FUND=NONE Moderate",
            "Cap.HighLiquidityNeed C5_LIQUIDITY_NEED=MORE_THAN_HALF Conservative",
        ];

        Assert.Equal(expected, V1.Caps.Select(c => $"{c.ReasonCode} {c.Question}={c.Option} {c.MaximumLevel}"));
    }

    [Theory]
    [InlineData(ProfileLevel.Conservative, 2, 20)]
    [InlineData(ProfileLevel.Moderate, 3, 40)]
    [InlineData(ProfileLevel.Balanced, 4, 60)]
    [InlineData(ProfileLevel.AggressiveGrowth, 5, 80)]
    public void V1_ProfileParameters_MatchBaseline(ProfileLevel level, int maxRisk, int equityShare)
    {
        var parameters = V1.ParametersFor(level);

        Assert.Equal((maxRisk, (decimal)equityShare), (parameters.MaxInstrumentRisk.Value, parameters.TargetEquityShare.Percent));
    }
}
