using VestAlign.Domain.Common;

namespace VestAlign.Application.Abstractions.Messaging;

/// <summary>A use case that changes state; the unit of work saves once after its handler succeeds.</summary>
#pragma warning disable CA1040 // Marker interface.
public interface ICommand<TResponse> : IRequest<TResponse>
    where TResponse : Result;
#pragma warning restore CA1040
