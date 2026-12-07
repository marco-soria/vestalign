using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Domain.Common;

namespace VestAlign.Infrastructure.Persistence;

/// <summary>
/// The single VestAlign database context and unit of work (ADR-0004). Entity sets arrive with their slices. After a
/// successful save it dispatches the domain events of the tracked aggregates (ADR-0003).
/// </summary>
public sealed class VestAlignDbContext(DbContextOptions<VestAlignDbContext> options, IDomainEventDispatcher domainEvents)
    : DbContext(options), IUnitOfWork
{
    public const string Schema = "vestalign";
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        // Events are taken only after the save succeeded, so a failed save keeps them on the aggregates.
        var aggregates = ChangeTracker.Entries<AggregateRoot>().Select(entry => entry.Entity).ToList();
        int written;
        try
        {
            written = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }

        var events = aggregates.SelectMany(aggregate => aggregate.TakeDomainEvents()).ToList();
        if (events.Count > 0)
        {
            await domainEvents.DispatchAsync(events, cancellationToken);
        }

        return written;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        // The same annotation UseVector() adds at runtime (unqualified, so no model difference). Not a trusted
        // extension: on the shared server an administrator creates it first (VA-AR-003).
        modelBuilder.HasPostgresExtension("vector");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VestAlignDbContext).Assembly);
    }
}
