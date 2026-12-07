namespace VestAlign.Domain.Common;

/// <summary>The kind of an expected failure; the Api maps each one to an HTTP status (ADR-0003).</summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    PreconditionFailed,
    PreconditionRequired,

    /// <summary>The request is well formed but its content cannot be processed (422).</summary>
    Unprocessable,

    /// <summary>The request content is over a size limit (413).</summary>
    ContentTooLarge,
}
