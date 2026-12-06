using VestAlign.Domain.Common;

namespace VestAlign.Application.Abstractions.Messaging;

/// <summary>Sends a command or query through the pipeline to its single handler.</summary>
public interface ISender
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        where TResponse : Result;
}
