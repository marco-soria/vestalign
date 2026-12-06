using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace VestAlign.Api.Errors;

// Unexpected faults: the same generic 500 in every environment; no exception text, stack trace, SQL or input value.
// Requests the server rejected while reading them (BadHttpRequestException, e.g. 413) keep their status with a generic
// title. Copied from FinGuard (D-35, D-88) and adapted.
internal sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public const string UnexpectedTitle = "An unexpected error occurred.";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        var (status, title) = exception is BadHttpRequestException badRequest
            ? (badRequest.StatusCode, ReasonPhrases.GetReasonPhrase(badRequest.StatusCode))
            : (StatusCodes.Status500InternalServerError, UnexpectedTitle);

        if (status == StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(logger, exception.GetType().FullName, traceId);
        }
        else
        {
            LogRejected(logger, status, traceId);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = status, Title = title },
        });
    }

    // The exception object is deliberately not passed: its message may carry data that must not be logged.
    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception {ExceptionType} (trace {TraceId})")]
    private static partial void LogUnhandled(ILogger logger, string? exceptionType, string traceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rejected request with status {StatusCode} (trace {TraceId})")]
    private static partial void LogRejected(ILogger logger, int statusCode, string traceId);
}
