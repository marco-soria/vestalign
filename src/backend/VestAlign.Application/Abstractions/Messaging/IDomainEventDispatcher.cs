using VestAlign.Domain.Common;

namespace VestAlign.Application.Abstractions.Messaging;

/// <summary>Called by the unit of work after a successful save; in-process, no outbox (ADR-0003).</summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken);
}
