using System.Diagnostics.CodeAnalysis;

namespace VestAlign.Domain.Common;

/// <summary>
/// An expected failure. <see cref="Code"/> is stable (<c>Area.Reason</c>, e.g. <c>Assessment.NotFound</c>);
/// <see cref="Message"/> is fixed text and never contains input values.
/// </summary>
[SuppressMessage("Naming", "CA1716", Justification = "Error is the agreed term (ADR-0003); VestAlign is C# only.")]
public record Error(string Code, string Message, ErrorType Type)
{
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);

    public static Error PreconditionFailed(string code, string message) => new(code, message, ErrorType.PreconditionFailed);

    public static Error PreconditionRequired(string code, string message) =>
        new(code, message, ErrorType.PreconditionRequired);

    public static Error Unprocessable(string code, string message) => new(code, message, ErrorType.Unprocessable);

    public static Error ContentTooLarge(string code, string message) => new(code, message, ErrorType.ContentTooLarge);
}
