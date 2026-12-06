namespace VestAlign.Domain.Common;

/// <summary>
/// Every field error of one request in a single <see cref="Error"/> of type <see cref="ErrorType.Validation"/>, so a
/// <see cref="Result"/> carries one error either way.
/// </summary>
public sealed record ValidationError : Error
{
    public const string ValidationCode = "Validation.Failed";

    public ValidationError(IEnumerable<FieldError> errors)
        : base(ValidationCode, "One or more fields are invalid.", ErrorType.Validation)
    {
        ArgumentNullException.ThrowIfNull(errors);
        Errors = [.. errors];
        if (Errors.Count == 0)
        {
            throw new ArgumentException("A validation error needs at least one field error.", nameof(errors));
        }
    }

    public IReadOnlyList<FieldError> Errors { get; }

    // Records compare collections by reference; two validation errors are equal when their field errors are.
    public bool Equals(ValidationError? other) => base.Equals(other) && Errors.SequenceEqual(other.Errors);

    public override int GetHashCode() => HashCode.Combine(base.GetHashCode(), Errors.Count);
}
