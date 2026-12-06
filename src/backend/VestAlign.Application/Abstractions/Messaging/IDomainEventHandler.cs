using System.Diagnostics.CodeAnalysis;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Abstractions.Messaging;

/// <summary>Reacts to a domain event after the change that raised it was saved (ADR-0003).</summary>
[SuppressMessage("Naming", "CA1711", Justification = "Not a .NET event handler delegate; named like ICommandHandler.")]
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}
