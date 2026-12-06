using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Messaging;

/// <summary>Innermost behavior: one <see cref="IUnitOfWork.SaveChangesAsync"/> after a successful command; queries pass through.</summary>
public sealed class UnitOfWorkBehavior<TRequest, TResponse>(IUnitOfWork unitOfWork) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request, PipelineStep<TResponse> nextStep, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(nextStep);
        var response = await nextStep(cancellationToken);
        if (request is ICommand<TResponse> && response.IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return response;
    }
}
