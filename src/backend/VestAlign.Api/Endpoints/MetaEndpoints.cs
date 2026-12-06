using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Meta.GetMeta;

namespace VestAlign.Api.Endpoints;

internal static class MetaEndpoints
{
    public static RouteGroupBuilder MapMetaEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/meta", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetMetaQuery(), cancellationToken)).ToHttpResult())
            .WithTags("Meta")
            .WithName("GetMeta")
            .WithSummary("Api version, build version and the educational disclaimer.")
            .Produces<MetaResponse>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Anonymous);
        return v1;
    }
}
