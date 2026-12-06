using VestAlign.Domain.Common;

namespace VestAlign.Domain.Suitability;

/// <summary>The stable code of an answer option within its question, such as <c>GT20</c>.</summary>
public sealed record OptionCode
{
    public static readonly Error Invalid = new(
        "Suitability.OptionCodeInvalid",
        "An option code must be 1 to 64 upper-case letters, digits or underscores, starting with a letter.",
        ErrorType.Validation);

    private OptionCode(string value) => Value = value;

    public string Value { get; }

    public static Result<OptionCode> Create(string? value) =>
        SuitabilityCode.IsValid(value) ? new OptionCode(value) : Invalid;

    public override string ToString() => Value;
}
