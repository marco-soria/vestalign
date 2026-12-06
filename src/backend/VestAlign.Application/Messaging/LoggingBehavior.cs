using Microsoft.Extensions.Logging;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Messaging;

/// <summary>Outermost behavior: logs the request type, the duration and the outcome code. Never the payload.</summary>
public sealed partial class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger, TimeProvider timeProvider) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    public const string SuccessOutcome = "Success";

    public async Task<TResponse> Handle(
        TRequest request, PipelineStep<TResponse> nextStep, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(nextStep);
        var started = timeProvider.GetTimestamp();
        var response = await nextStep(cancellationToken);
        var elapsed = timeProvider.GetElapsedTime(started);
        LogHandled(logger, typeof(TRequest).Name, (long)elapsed.TotalMilliseconds, response.Error?.Code ?? SuccessOutcome);
        return response;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Handled {RequestName} in {ElapsedMilliseconds} ms: {Outcome}")]
    private static partial void LogHandled(ILogger logger, string requestName, long elapsedMilliseconds, string outcome);
}
