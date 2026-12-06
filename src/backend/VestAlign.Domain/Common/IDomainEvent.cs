namespace VestAlign.Domain.Common;

/// <summary>Something that happened inside an aggregate, dispatched in-process after a successful save (ADR-0003).</summary>
#pragma warning disable CA1040 // Marker interface: handlers are resolved by the event type.
public interface IDomainEvent;
#pragma warning restore CA1040
