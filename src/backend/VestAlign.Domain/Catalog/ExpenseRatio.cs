using VestAlign.Domain.Common;

namespace VestAlign.Domain.Catalog;

/// <summary>An expense ratio in percent (<c>0.03</c> = 0.03 %), from 0 up to but excluding 2, and its as-of date.</summary>
public sealed record ExpenseRatio
{
    public const decimal Min = 0m;
    public const decimal UpperBound = 2m;

    public static readonly Error OutOfRange = new(
        "Catalog.ExpenseRatioOutOfRange", "An expense ratio must be at least 0 and below 2 percent.", ErrorType.Validation);

    private ExpenseRatio(decimal percent, DateOnly asOf)
    {
        Percent = percent;
        AsOf = asOf;
    }

    public decimal Percent { get; }

    public DateOnly AsOf { get; }

    public static Result<ExpenseRatio> Create(decimal percent, DateOnly asOf) =>
        percent is >= Min and < UpperBound ? new ExpenseRatio(percent, asOf) : OutOfRange;
}
