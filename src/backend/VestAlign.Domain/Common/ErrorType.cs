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
}
