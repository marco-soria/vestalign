using VestAlign.Domain.Common;

namespace VestAlign.Application.Abstractions.Messaging;

/// <summary>A use case that only reads; never saved by the unit of work.</summary>
#pragma warning disable CA1040 // Marker interface.
public interface IQuery<TResponse> : IRequest<TResponse>
    where TResponse : Result;
#pragma warning restore CA1040
