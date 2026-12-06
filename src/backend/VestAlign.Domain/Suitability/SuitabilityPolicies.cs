using VestAlign.Domain.Common;

namespace VestAlign.Domain.Suitability;

/// <summary>Every suitability policy ever published. Add a version next to the others; never edit one (VA-D-112).</summary>
public static class SuitabilityPolicies
{
    public static readonly Error NotFound =
        Error.NotFound("SuitabilityPolicy.NotFound", "The suitability policy version does not exist.");

    /// <summary>Questionnaire v1, baseline 3.1 and 3.2.</summary>
    public static SuitabilityPolicy V1 { get; } = BuildV1();

    public static SuitabilityPolicy Current => V1;

    public static Result<SuitabilityPolicy> Get(int version) => version switch
    {
        1 => V1,
        _ => NotFound,
    };

    private static SuitabilityPolicy BuildV1()
    {
        var policy = SuitabilityPolicy.Create(
            version: 1,
            questions:
            [
                Question("C1_HORIZON", Axis.Capacity, ("LT1", 0), ("Y1_2", 1), ("Y3_5", 2), ("Y6_10", 3), ("Y11_20", 4), ("GT20", 4)),
                Question("C2_EMERGENCY_FUND", Axis.Capacity, ("NONE", 0), ("LT3", 1), ("M3_6", 3), ("GT6", 4)),
                Question("C3_SHARE_OF_ASSETS", Axis.Capacity, ("GT75", 0), ("P50_75", 1), ("P25_50", 3), ("LT25", 4)),
                Question("C4_INCOME_STABILITY", Axis.Capacity, ("NONE_OR_UNCERTAIN", 0), ("VARIABLE", 1), ("STABLE", 3), ("VERY_STABLE", 4)),
                Question("C5_LIQUIDITY_NEED", Axis.Capacity, ("MORE_THAN_HALF", 0), ("LESS_THAN_HALF", 2), ("NO", 4)),
                Question("T1_DRAWDOWN_REACTION", Axis.Tolerance, ("SELL_ALL", 0), ("SELL_SOME", 1), ("HOLD", 3), ("BUY_MORE", 4)),
                Question("T2_PRIMARY_GOAL", Axis.Tolerance, ("PRESERVE", 0), ("INCOME", 1), ("GROWTH_AND_INCOME", 3), ("LONG_TERM_GROWTH", 4)),
                Question("T3_RANGE_CHOICE", Axis.Tolerance, ("A", 0), ("B", 1), ("C", 3), ("D", 4)),
                Question("T4_LOSS_EXPERIENCE", Axis.Tolerance, ("NEVER_INVESTED", 0), ("NO_SUCH_FALL", 1), ("YES_SOLD", 1), ("YES_HELD", 4)),
                Question("T5_KNOWLEDGE", Axis.Tolerance, ("NONE", 0), ("BASIC", 1), ("GOOD", 3), ("ADVANCED", 4)),
            ],
            levelBands:
            [
                new LevelBand(0, 24, ProfileLevel.Conservative),
                new LevelBand(25, 49, ProfileLevel.Moderate),
                new LevelBand(50, 74, ProfileLevel.Balanced),
                new LevelBand(75, 100, ProfileLevel.AggressiveGrowth),
            ],
            caps:
            [
                Cap(CapReasonCodes.HorizonUnderOneYear, "C1_HORIZON", "LT1", ProfileLevel.Conservative),
                Cap(CapReasonCodes.HorizonUnderThreeYears, "C1_HORIZON", "Y1_2", ProfileLevel.Moderate),
                Cap(CapReasonCodes.HorizonUnderSixYears, "C1_HORIZON", "Y3_5", ProfileLevel.Balanced),
                Cap(CapReasonCodes.NoEmergencyFund, "C2_EMERGENCY_FUND", "NONE", ProfileLevel.Moderate),
                Cap(CapReasonCodes.HighLiquidityNeed, "C5_LIQUIDITY_NEED", "MORE_THAN_HALF", ProfileLevel.Conservative),
            ],
            parameters:
            [
                Parameters(ProfileLevel.Conservative, 2, 20m),
                Parameters(ProfileLevel.Moderate, 3, 40m),
                Parameters(ProfileLevel.Balanced, 4, 60m),
                Parameters(ProfileLevel.AggressiveGrowth, 5, 80m),
            ]);

        // A built-in policy that fails validation is a programming fault, not an expected failure.
        return policy.IsSuccess ? policy.Value : throw new InvalidOperationException("Suitability policy v1 is invalid.");
    }

    private static QuestionDefinition Question(string code, Axis axis, params (string Code, int Points)[] options) =>
        new(QuestionCode.Create(code).Value, axis, [.. options.Select(o => new OptionDefinition(OptionCode.Create(o.Code).Value, o.Points))]);

    private static CapDefinition Cap(string reasonCode, string question, string option, ProfileLevel maximum) =>
        new(reasonCode, QuestionCode.Create(question).Value, OptionCode.Create(option).Value, maximum);

    private static ProfileParameters Parameters(ProfileLevel level, int maxRisk, decimal equityShare) =>
        new(level, RiskLevel.Create(maxRisk).Value, EquityShare.Create(equityShare).Value);
}
