using VestAlign.Domain.Suitability;
using static VestAlign.Domain.UnitTests.Suitability.TestAnswers;

namespace VestAlign.Domain.UnitTests.Suitability;

/// <summary>Boundary tables, caps, binding axis and notice of policy v1 (baseline 3.2, Brief #8).</summary>
public sealed class SuitabilityScorerTests
{
    private const string MaxCapacity = "GT20 GT6 LT25 VERY_STABLE NO";
    private const string MaxTolerance = "BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED";

    [Theory]
    [InlineData(0, ProfileLevel.Conservative)]
    [InlineData(20, ProfileLevel.Conservative)]
    [InlineData(24, ProfileLevel.Conservative)]
    [InlineData(25, ProfileLevel.Moderate)]
    [InlineData(45, ProfileLevel.Moderate)]
    [InlineData(49, ProfileLevel.Moderate)]
    [InlineData(50, ProfileLevel.Balanced)]
    [InlineData(70, ProfileLevel.Balanced)]
    [InlineData(74, ProfileLevel.Balanced)]
    [InlineData(75, ProfileLevel.AggressiveGrowth)]
    [InlineData(100, ProfileLevel.AggressiveGrowth)]
    public void LevelFor_ScoreAtBoundary_ReturnsBand(int score, ProfileLevel expected)
    {
        Assert.Equal(expected, SuitabilityPolicies.V1.LevelFor(RiskScore.Create(score).Value));
    }

    [Theory]
    [InlineData(0, ProfileLevel.Conservative)]
    [InlineData(20, ProfileLevel.Conservative)]
    [InlineData(25, ProfileLevel.Moderate)]
    [InlineData(45, ProfileLevel.Moderate)]
    [InlineData(50, ProfileLevel.Balanced)]
    [InlineData(70, ProfileLevel.Balanced)]
    [InlineData(75, ProfileLevel.AggressiveGrowth)]
    [InlineData(100, ProfileLevel.AggressiveGrowth)]
    public void Evaluate_ToleranceAnswersScoringAtBoundary_ReturnsBand(int score, ProfileLevel expected)
    {
        var result = Evaluate($"{MaxCapacity} / {ToleranceAnswersScoring(score)}");

        Assert.Equal((score, expected), (result.ToleranceScore.Value, result.ToleranceLevel));
    }

    [Theory]
    [InlineData("LT1 GT6 LT25 VERY_STABLE NO", CapReasonCodes.HorizonUnderOneYear, ProfileLevel.Conservative)]
    [InlineData("Y1_2 GT6 LT25 VERY_STABLE NO", CapReasonCodes.HorizonUnderThreeYears, ProfileLevel.Moderate)]
    [InlineData("Y3_5 GT6 LT25 VERY_STABLE NO", CapReasonCodes.HorizonUnderSixYears, ProfileLevel.Balanced)]
    [InlineData("GT20 NONE LT25 VERY_STABLE NO", CapReasonCodes.NoEmergencyFund, ProfileLevel.Moderate)]
    [InlineData("GT20 GT6 LT25 VERY_STABLE MORE_THAN_HALF", CapReasonCodes.HighLiquidityNeed, ProfileLevel.Conservative)]
    public void Evaluate_EachCapAlone_LowersAggressiveGrowthCapacityToItsMaximum(string capacity, string cap, ProfileLevel maximum)
    {
        var result = Evaluate($"{capacity} / {MaxTolerance}");

        Assert.Equal(ProfileLevel.AggressiveGrowth, result.CapacityLevel);
        Assert.Equal([cap], result.AppliedCaps);
        Assert.Equal((maximum, maximum), (result.CappedCapacityLevel, result.Profile));
        Assert.Equal(BindingAxis.Capacity, result.BindingAxis);
    }

    [Theory]
    [InlineData("Y3_5 LT3 P25_50 STABLE NO", ProfileLevel.Balanced)]                     // cap Balanced, capacity Balanced
    [InlineData("Y3_5 LT3 P50_75 VARIABLE NO", ProfileLevel.Moderate)]                   // cap Balanced, capacity Moderate
    [InlineData("GT20 NONE GT75 VARIABLE NO", ProfileLevel.Moderate)]                    // cap Moderate, capacity Moderate
    [InlineData("GT20 NONE GT75 NONE_OR_UNCERTAIN MORE_THAN_HALF", ProfileLevel.Conservative)] // both caps at or above
    public void Evaluate_TriggeredCapAtOrAboveCapacity_IsNotListed(string capacity, ProfileLevel level)
    {
        var result = Evaluate($"{capacity} / {MaxTolerance}");

        Assert.Empty(result.AppliedCaps);
        Assert.Equal((level, level), (result.CapacityLevel, result.CappedCapacityLevel));
    }

    [Fact]
    public void Evaluate_SeveralCapsBelowCapacity_ListsThemInPolicyOrderAndTakesTheLowest()
    {
        // Capacity 40 Moderate: the Moderate cap (no emergency fund) changes nothing and is not listed.
        var result = Evaluate($"LT1 NONE LT25 VERY_STABLE MORE_THAN_HALF / {MaxTolerance}");

        Assert.Equal((40, ProfileLevel.Moderate), (result.CapacityScore.Value, result.CapacityLevel));
        Assert.Equal([CapReasonCodes.HorizonUnderOneYear, CapReasonCodes.HighLiquidityNeed], result.AppliedCaps);
        Assert.Equal(ProfileLevel.Conservative, result.CappedCapacityLevel);
    }

    [Fact]
    public void Evaluate_TwoCapsWithTheSameMaximum_ListsBoth()
    {
        var result = Evaluate($"Y1_2 NONE LT25 VERY_STABLE NO / {MaxTolerance}");

        Assert.Equal([CapReasonCodes.HorizonUnderThreeYears, CapReasonCodes.NoEmergencyFund], result.AppliedCaps);
        Assert.Equal(ProfileLevel.Moderate, result.CappedCapacityLevel);
    }

    [Fact]
    public void Evaluate_ToleranceOneLevelAboveCappedCapacity_HasNoNotice()
    {
        // Capped capacity Moderate, tolerance 65 Balanced.
        var result = Evaluate("Y1_2 GT6 LT25 VERY_STABLE NO / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL GOOD");

        Assert.Equal((ProfileLevel.Moderate, ProfileLevel.Balanced), (result.CappedCapacityLevel, result.ToleranceLevel));
        Assert.Equal(BindingAxis.Capacity, result.BindingAxis);
        Assert.Empty(result.Notices);
    }

    [Fact]
    public void Evaluate_ToleranceTwoLevelsAboveCappedCapacity_HasNotice()
    {
        // Capped capacity Moderate, tolerance 75 AggressiveGrowth.
        var result = Evaluate("Y1_2 GT6 LT25 VERY_STABLE NO / HOLD LONG_TERM_GROWTH D NO_SUCH_FALL GOOD");

        Assert.Equal([NoticeCodes.ToleranceExceedsCapacity], result.Notices);
    }

    [Fact]
    public void Evaluate_ToleranceFarAboveUncappedButNotCappedCapacity_UsesCappedCapacityForNotice()
    {
        // Capacity 40 Moderate is uncapped; tolerance 65 Balanced is one level above: no notice.
        var result = Evaluate("Y6_10 LT3 GT75 NONE_OR_UNCERTAIN NO / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL GOOD");

        Assert.Equal((ProfileLevel.Moderate, ProfileLevel.Balanced), (result.CappedCapacityLevel, result.ToleranceLevel));
        Assert.Empty(result.Notices);
    }

    [Theory]
    [InlineData("LT1", HorizonBand.LT1)]
    [InlineData("Y1_2", HorizonBand.Y1_2)]
    [InlineData("Y3_5", HorizonBand.Y3_5)]
    [InlineData("Y6_10", HorizonBand.Y6_10)]
    [InlineData("Y11_20", HorizonBand.Y11_20)]
    [InlineData("GT20", HorizonBand.GT20)]
    public void Evaluate_HorizonAnswer_SetsHorizonBand(string horizon, HorizonBand expected)
    {
        Assert.Equal(expected, Evaluate($"{horizon} GT6 LT25 VERY_STABLE NO / {MaxTolerance}").HorizonBand);
    }

    // The first tolerance answer combination, in option order, whose points sum to score / 5.
    private static string ToleranceAnswersScoring(int score)
    {
        var tolerance = SuitabilityPolicies.V1.Questions.Where(q => q.Axis == Axis.Tolerance).ToArray();
        IEnumerable<OptionDefinition[]> combinations = [[]];
        foreach (var question in tolerance)
        {
            combinations = combinations.SelectMany(c => question.Options.Select(o => (OptionDefinition[])[.. c, o]));
        }

        return string.Join(' ', combinations.First(c => c.Sum(o => o.Points) * 5 == score).Select(o => o.Code.Value));
    }
}
