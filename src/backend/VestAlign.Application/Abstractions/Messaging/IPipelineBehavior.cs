using VestAlign.Domain.Common;

namespace VestAlign.Application.Abstractions.Messaging;

/// <summary>The next step of the pipeline: the next behavior, or the handler itself.</summary>
public delegate Task<TResponse> PipelineStep<TResponse>(CancellationToken cancellationToken);

/// <summary>Wraps every handler call; the first registered behavior is the outermost (ADR-0003).</summary>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    Task<TResponse> Handle(TRequest request, PipelineStep<TResponse> nextStep, CancellationToken cancellationToken);
}
