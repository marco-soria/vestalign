using VestAlign.Domain.Common;

namespace VestAlign.Domain.Suitability;

/// <summary>A capacity or tolerance score: an integer from 0 to 100 (baseline 3.2).</summary>
public sealed record RiskScore
{
    public const int Min = 0;
    public const int Max = 100;

    public static readonly Error OutOfRange =
        new("Suitability.RiskScoreOutOfRange", "A risk score must be between 0 and 100.", ErrorType.Validation);

    private RiskScore(int value) => Value = value;

    public int Value { get; }

    public static Result<RiskScore> Create(int value) =>
        value is >= Min and <= Max ? new RiskScore(value) : OutOfRange;
}
