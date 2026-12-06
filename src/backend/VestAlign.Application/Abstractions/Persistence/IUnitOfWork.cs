namespace VestAlign.Application.Abstractions.Persistence;

/// <summary>Commits the changes of one command in one call (ADR-0004).</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
