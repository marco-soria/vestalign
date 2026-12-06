using VestAlign.Domain.Common;

namespace VestAlign.Application.Abstractions.Messaging;

/// <summary>Base of <see cref="ICommand{TResponse}"/> and <see cref="IQuery{TResponse}"/>; not implemented directly.</summary>
#pragma warning disable CA1040 // Marker interface: the response type drives dispatch.
public interface IRequest<TResponse>
    where TResponse : Result;
#pragma warning restore CA1040
