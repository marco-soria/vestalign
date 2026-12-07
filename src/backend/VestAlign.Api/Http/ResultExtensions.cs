using Microsoft.AspNetCore.Http.HttpResults;
using VestAlign.Domain.Common;

namespace VestAlign.Api.Http;

/// <summary>
/// Maps a <see cref="Result"/> to HTTP: success as the endpoint asks (204 by default, 200 or 201 through
/// <c>onSuccess</c>), failure as RFC 9457 ProblemDetails with the stable <c>code</c> extension (<c>traceId</c> is added
/// by <c>AddProblemDetails</c>).
/// </summary>
public static class ResultExtensions
{
    public static IResult ToHttpResult(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }

    public static IResult ToHttpResult<T>(this Result<T> result) => result.ToHttpResult(value => TypedResults.Ok(value));

    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);
        return result.IsSuccess ? onSuccess(result.Value) : result.Error.ToProblem();
    }

    private static IResult ToProblem(this Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error is ValidationError validation)
        {
            // field -> codes; the field messages stay out of the body: they are fixed text the client maps by code.
            var errors = validation.Errors
                .GroupBy(field => field.Field, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(field => field.Code).ToArray(), StringComparer.Ordinal);
            return TypedResults.ValidationProblem(errors, detail: error.Message, title: "Validation failed", extensions: extensions);
        }

        var (status, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation failed"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource not found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorType.PreconditionFailed => (StatusCodes.Status412PreconditionFailed, "Precondition failed"),
            ErrorType.PreconditionRequired => (StatusCodes.Status428PreconditionRequired, "Precondition required"),
            ErrorType.Unprocessable => (StatusCodes.Status422UnprocessableEntity, "Unprocessable content"),
            ErrorType.ContentTooLarge => (StatusCodes.Status413PayloadTooLarge, "Content too large"),
            _ => throw new ArgumentOutOfRangeException(nameof(error), error.Type, "Unknown error type."),
        };
        return TypedResults.Problem(title: title, detail: error.Message, statusCode: status, extensions: extensions);
    }
}
