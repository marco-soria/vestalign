using VestAlign.Domain.Common;

namespace VestAlign.Domain.Suitability;

/// <summary>A share of equities in percent, from 0 to 100. Shares are <c>decimal</c> and compared unrounded.</summary>
public sealed record EquityShare
{
    public const decimal Min = 0m;
    public const decimal Max = 100m;

    public static readonly Error OutOfRange =
        new("Suitability.EquityShareOutOfRange", "An equity share must be between 0 and 100 percent.", ErrorType.Validation);

    private EquityShare(decimal percent) => Percent = percent;

    public decimal Percent { get; }

    public static Result<EquityShare> Create(decimal percent) =>
        percent is >= Min and <= Max ? new EquityShare(percent) : OutOfRange;
}
