using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Methodology.GetMethodology;

namespace VestAlign.Api.Endpoints;

internal static class MethodologyEndpoints
{
    // The rules change only with a new policy version, which ships with a new build.
    public const string CacheControl = "public, max-age=3600";

    public static RouteGroupBuilder MapMethodologyEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/methodology", async (ISender sender, HttpResponse response, CancellationToken cancellationToken) =>
                (await sender.Send(new GetMethodologyQuery(), cancellationToken)).ToHttpResult(methodology =>
                {
                    response.Headers.CacheControl = CacheControl;
                    return TypedResults.Ok(methodology);
                }))
            .WithTags("Methodology")
            .WithName("GetMethodology")
            .WithSummary("The published rules of the current suitability policy: wording with points, level bands, caps and profile parameters.")
            .Produces<MethodologyResponse>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Anonymous);
        return v1;
    }
}
