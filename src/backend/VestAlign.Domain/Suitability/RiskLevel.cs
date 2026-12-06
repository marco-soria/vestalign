using VestAlign.Domain.Common;

namespace VestAlign.Domain.Suitability;

/// <summary>An instrument risk level on the Vanguard scale: an integer from 1 (lowest) to 5 (highest).</summary>
public sealed record RiskLevel
{
    public const int Min = 1;
    public const int Max = 5;

    public static readonly Error OutOfRange =
        new("Suitability.RiskLevelOutOfRange", "A risk level must be between 1 and 5.", ErrorType.Validation);

    private RiskLevel(int value) => Value = value;

    public int Value { get; }

    public static Result<RiskLevel> Create(int value) =>
        value is >= Min and <= Max ? new RiskLevel(value) : OutOfRange;
}
