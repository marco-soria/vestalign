using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Messaging;

/// <summary>Runs every validator of the request; any field error short-circuits with one <see cref="ValidationError"/>.</summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    public Task<TResponse> Handle(
        TRequest request, PipelineStep<TResponse> nextStep, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(nextStep);
        var errors = validators.SelectMany(validator => validator.Validate(request)).ToList();
        return errors.Count == 0
            ? nextStep(cancellationToken)
            : Task.FromResult(ResultFailure<TResponse>.Create(new ValidationError(errors)));
    }
}
