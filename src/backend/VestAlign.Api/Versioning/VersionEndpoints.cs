using System.Reflection;
using VestAlign.Api.RequestProtection;

namespace VestAlign.Api.Versioning;

/// <summary>
/// Release verification (contract row 15, adapted from FinGuard D-481): the commit SHA baked into this build, so a
/// deploy check can compare it with the expected SHA. A build fact of the composition root, not a use case: no
/// mediator. Anonymous, rate-limited like any anonymous request, nothing but the SHA, never cached.
/// </summary>
internal static class VersionEndpoints
{
    public const string MetadataKey = "VestAlignSha";

    // Set at build time by -p:VestAlignSha (VestAlign.Api.csproj); "dev" for local builds.
    internal static readonly string Sha = typeof(VersionEndpoints).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == MetadataKey).Value!;

    public static RouteGroupBuilder MapVersionEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/version", (HttpContext context) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return TypedResults.Ok(new VersionResponse(Sha));
            })
            .WithTags("Release")
            .WithName("GetVersion")
            .WithSummary("The full commit SHA this api was built from, or \"dev\" for a local build.")
            .Produces<VersionResponse>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Anonymous);
        return v1;
    }
}

internal sealed record VersionResponse(string Sha);
