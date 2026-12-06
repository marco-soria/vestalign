using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using VestAlign.Api.Http;
using VestAlign.Domain.Common;

namespace VestAlign.Api.IntegrationTests;

/// <summary>
/// Test-only routes, added by the factory and never by the Api: <c>/test/errors/{ErrorType}</c> returns a failed result
/// through <see cref="ResultExtensions.ToHttpResult(Result)"/>, <c>/test/throw</c> throws, <c>/test/body</c> reads the
/// request body and answers 204. They run after the Api's
/// pipeline, so the exception handler and the status-code pages wrap them as they wrap real endpoints.
/// </summary>
internal static class ErrorProbe
{
    public const string ErrorsPath = "/test/errors/";
    public const string ThrowPath = "/test/throw";
    public const string BodyPath = "/test/body";

    // Would leak if the handler wrote exception text: exception message, SQL and an input value.
    public const string ExceptionSecret = "SELECT secret FROM vestalign.answers WHERE answer = 'T5'";

    public static void Map(IWebHostBuilder builder) =>
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, Filter>());

    private sealed class Filter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Run(context =>
            {
                var path = context.Request.Path.Value ?? string.Empty;
                if (path == ThrowPath)
                {
                    throw new InvalidOperationException(ExceptionSecret);
                }

                if (path == BodyPath)
                {
                    return DrainBody(context);
                }

                if (path.StartsWith(ErrorsPath, StringComparison.Ordinal)
                    && Enum.TryParse<ErrorType>(path[ErrorsPath.Length..], out var type))
                {
                    return Failure(type).ToHttpResult().ExecuteAsync(context);
                }

                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            });
        };

        private static async Task DrainBody(HttpContext context)
        {
            await context.Request.Body.CopyToAsync(Stream.Null, context.RequestAborted);
            context.Response.StatusCode = StatusCodes.Status204NoContent;
        }

        private static Result Failure(ErrorType type) => type == ErrorType.Validation
            ? new ValidationError([
                new FieldError("name", "Name.Required", "The name is required."),
                new FieldError("name", "Name.TooShort", "The name is too short."),
                new FieldError("age", "Age.OutOfRange", "The age is out of range."),
            ])
            : new Error($"Probe.{type}", "Fixed probe text.", type);
    }
}
