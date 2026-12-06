using VestAlign.Domain.Suitability;
using static VestAlign.Domain.Suitability.BindingAxis;
using static VestAlign.Domain.Suitability.CapReasonCodes;
using static VestAlign.Domain.Suitability.ProfileLevel;

namespace VestAlign.Domain.UnitTests.Suitability;

/// <summary>
/// Golden personas for policy v1, copied from docs/briefs/brief-08-suitability-domain.md ("Golden personas"). The
/// expected values are binding: a rule change updates this table in the same PR, with a decisions delta.
/// </summary>
public sealed class GoldenPersonaTests
{
    private sealed record Persona(
        string Answers,
        int CapacityScore,
        ProfileLevel CapacityLevel,
        int ToleranceScore,
        ProfileLevel ToleranceLevel,
        string[] Caps,
        ProfileLevel CappedCapacity,
        ProfileLevel Final,
        BindingAxis Binding,
        bool ToleranceExceedsCapacity);

    private static readonly Dictionary<string, Persona> Personas = new()
    {
        ["P01 all minimum"] = new("LT1 NONE GT75 NONE_OR_UNCERTAIN MORE_THAN_HALF / SELL_ALL PRESERVE A NEVER_INVESTED NONE",
            0, Conservative, 0, Conservative, [], Conservative, Conservative, Both, false),
        ["P02 all maximum"] = new("GT20 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED",
            100, AggressiveGrowth, 100, AggressiveGrowth, [], AggressiveGrowth, AggressiveGrowth, Both, false),
        ["P03 bold saver, short horizon"] = new("Y1_2 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED",
            85, AggressiveGrowth, 100, AggressiveGrowth, [HorizonUnderThreeYears], Moderate, Moderate, Capacity, true),
        ["P04 no emergency fund"] = new("GT20 NONE LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED",
            80, AggressiveGrowth, 100, AggressiveGrowth, [NoEmergencyFund], Moderate, Moderate, Capacity, true),
        ["P05 big liquidity need"] = new("Y6_10 GT6 LT25 STABLE MORE_THAN_HALF / HOLD GROWTH_AND_INCOME C YES_HELD GOOD",
            70, Balanced, 80, AggressiveGrowth, [HighLiquidityNeed], Conservative, Conservative, Capacity, true),
        ["P06 cautious, strong capacity"] = new("GT20 GT6 LT25 VERY_STABLE NO / SELL_ALL PRESERVE A NEVER_INVESTED BASIC",
            100, AggressiveGrowth, 5, Conservative, [], AggressiveGrowth, Conservative, Tolerance, false),
        ["P07 balanced mid-career"] = new("Y11_20 M3_6 P25_50 STABLE LESS_THAN_HALF / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL GOOD",
            75, AggressiveGrowth, 65, Balanced, [], AggressiveGrowth, Balanced, Tolerance, false),
        ["P08 moderate, 3-5 years"] = new("Y3_5 M3_6 P25_50 STABLE NO / SELL_SOME GROWTH_AND_INCOME B NO_SUCH_FALL BASIC",
            75, AggressiveGrowth, 35, Moderate, [HorizonUnderSixYears], Balanced, Moderate, Tolerance, false),
        ["P09 tolerance at 25"] = new("Y6_10 LT3 GT75 NONE_OR_UNCERTAIN NO / SELL_SOME INCOME B NO_SUCH_FALL BASIC",
            40, Moderate, 25, Moderate, [], Moderate, Moderate, Both, false),
        ["P10 tolerance at 50"] = new("Y6_10 M3_6 P25_50 VARIABLE NO / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL NONE",
            70, Balanced, 50, Balanced, [], Balanced, Balanced, Both, false),
        ["P11 tolerance at 75"] = new("Y6_10 M3_6 P25_50 STABLE NO / HOLD LONG_TERM_GROWTH D NO_SUCH_FALL GOOD",
            80, AggressiveGrowth, 75, AggressiveGrowth, [], AggressiveGrowth, AggressiveGrowth, Both, false),
        ["P12 young, under one year"] = new("LT1 LT3 P50_75 VARIABLE NO / BUY_MORE LONG_TERM_GROWTH D NEVER_INVESTED BASIC",
            35, Moderate, 65, Balanced, [HorizonUnderOneYear], Conservative, Conservative, Capacity, true),
    };

    public static TheoryData<string> PersonaNames => [.. Personas.Keys];

    [Theory]
    [MemberData(nameof(PersonaNames))]
    public void Evaluate_GoldenPersona_MatchesBriefTable(string name)
    {
        var p = Personas[name];

        var result = TestAnswers.Evaluate(p.Answers);

        Assert.Equal(1, result.PolicyVersion);
        Assert.Equal((p.CapacityScore, p.CapacityLevel), (result.CapacityScore.Value, result.CapacityLevel));
        Assert.Equal((p.ToleranceScore, p.ToleranceLevel), (result.ToleranceScore.Value, result.ToleranceLevel));
        Assert.Equal(p.Caps, result.AppliedCaps);
        Assert.Equal(p.CappedCapacity, result.CappedCapacityLevel);
        Assert.Equal(p.Final, result.Profile);
        Assert.Equal(p.Binding, result.BindingAxis);
        Assert.Equal(p.ToleranceExceedsCapacity ? [NoticeCodes.ToleranceExceedsCapacity] : [], result.Notices);
        Assert.Equal(SuitabilityPolicies.V1.ParametersFor(p.Final), result.Parameters);
        Assert.Equal(Enum.Parse<HorizonBand>(p.Answers.Split(' ')[0]), result.HorizonBand);
    }

    [Fact]
    public void Personas_CoverTheBriefTable()
    {
        Assert.Equal(12, Personas.Count);
    }
}
