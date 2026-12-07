namespace VestAlign.Application.Abstractions.Persistence;

/// <summary>
/// A save lost an optimistic-concurrency race: a row changed since it was read (ADR-0004). Thrown by
/// <see cref="IUnitOfWork.SaveChangesAsync"/>, so the Application layer needs no EF Core type to map it to a 412.
/// </summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("A row changed since it was read.", innerException);
