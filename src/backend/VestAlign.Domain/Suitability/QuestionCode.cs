using VestAlign.Domain.Common;

namespace VestAlign.Domain.Suitability;

/// <summary>The stable code of a questionnaire question, such as <c>C1_HORIZON</c>.</summary>
public sealed record QuestionCode
{
    public static readonly Error Invalid = new(
        "Suitability.QuestionCodeInvalid",
        "A question code must be 1 to 64 upper-case letters, digits or underscores, starting with a letter.",
        ErrorType.Validation);

    private QuestionCode(string value) => Value = value;

    public string Value { get; }

    public static Result<QuestionCode> Create(string? value) =>
        SuitabilityCode.IsValid(value) ? new QuestionCode(value) : Invalid;

    public override string ToString() => Value;
}
