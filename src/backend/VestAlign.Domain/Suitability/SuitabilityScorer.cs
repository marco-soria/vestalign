namespace VestAlign.Domain.Suitability;

/// <summary>
/// Turns a complete answer set into a risk profile (baseline 3.2). A pure function of the policy and the answers:
/// integer arithmetic, no clock, no I/O (ADR-0002).
/// </summary>
public static class SuitabilityScorer
{
    /// <summary>A tolerance this many levels above the capped capacity raises <see cref="NoticeCodes.ToleranceExceedsCapacity"/>.</summary>
    public const int NoticeLevelGap = 2;

    public static SuitabilityResult Evaluate(SuitabilityPolicy policy, AnswerSet answers)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(answers);
        if (answers.PolicyVersion != policy.Version)
        {
            throw new ArgumentException("The answers were validated against another policy version.", nameof(answers));
        }

        var capacityScore = Score(policy, answers, Axis.Capacity);
        var toleranceScore = Score(policy, answers, Axis.Tolerance);
        var capacityLevel = policy.LevelFor(capacityScore);
        var toleranceLevel = policy.LevelFor(toleranceScore);

        // Applied caps: triggered caps that lower the uncapped capacity, in policy order (VA-D-114).
        var appliedCaps = policy.Caps
            .Where(c => answers[c.Question] == c.Option && c.MaximumLevel < capacityLevel)
            .ToArray();
        var cappedCapacityLevel = appliedCaps.Length == 0 ? capacityLevel : appliedCaps.Min(c => c.MaximumLevel);

        var profile = cappedCapacityLevel < toleranceLevel ? cappedCapacityLevel : toleranceLevel;
        var bindingAxis = cappedCapacityLevel < toleranceLevel ? BindingAxis.Capacity
            : toleranceLevel < cappedCapacityLevel ? BindingAxis.Tolerance
            : BindingAxis.Both;
        string[] notices = toleranceLevel >= cappedCapacityLevel + NoticeLevelGap
            ? [NoticeCodes.ToleranceExceedsCapacity]
            : [];

        return new SuitabilityResult(
            policy.Version,
            capacityScore,
            capacityLevel,
            toleranceScore,
            toleranceLevel,
            Array.AsReadOnly(appliedCaps.Select(c => c.ReasonCode).ToArray()),
            cappedCapacityLevel,
            profile,
            bindingAxis,
            Array.AsReadOnly(notices),
            Enum.Parse<HorizonBand>(answers[SuitabilityPolicy.HorizonQuestion].Value),
            policy.ParametersFor(profile));
    }

    // Score = points sum x 100 / 20 = sum x 5; the policy guarantees an axis maximum of 20, so it is exact.
    private static RiskScore Score(SuitabilityPolicy policy, AnswerSet answers, Axis axis) =>
        RiskScore.Create(
            policy.Questions
                .Where(q => q.Axis == axis)
                .Sum(q => q.Options.First(o => o.Code == answers[q.Code]).Points)
            * (RiskScore.Max / SuitabilityPolicy.AxisMaximumPoints)).Value;
}
