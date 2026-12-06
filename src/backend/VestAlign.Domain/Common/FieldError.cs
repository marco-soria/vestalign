namespace VestAlign.Domain.Common;

/// <summary>One invalid field: its name as the client sent it, a stable code and fixed text.</summary>
public sealed record FieldError(string Field, string Code, string Message);
