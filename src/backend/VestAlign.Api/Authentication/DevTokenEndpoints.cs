using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Domain.Common;

namespace VestAlign.Api.Authentication;

internal static class DevTokenEndpoints
{
    public const string Path = "/dev/token";
    public const string UnknownUserCode = "DevAuth.User.Unknown";

    /// <summary>Maps <c>POST /dev/token</c>. The caller maps it only when the development issuer is active.</summary>
    public static IEndpointRouteBuilder MapDevTokenEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Path, (DevTokenRequest request, DevTokenIssuer issuer, TimeProvider timeProvider) =>
                Issue(request, issuer, timeProvider).ToHttpResult())
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Anonymous)
            .WithTags("Development")
            .WithName("IssueDevToken")
            .WithSummary("Development only: issues an access token for the user investor or admin.")
            .Produces<DevToken>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return endpoints;
    }

    private static Result<DevToken> Issue(DevTokenRequest request, DevTokenIssuer issuer, TimeProvider timeProvider) =>
        DevIdentities.Find(request.User) is { } identity
            ? issuer.CreateToken(identity, timeProvider.GetUtcNow())
            : new ValidationError([new FieldError("user", UnknownUserCode, "The user is not a development identity.")]);
}

internal sealed record DevTokenRequest(string? User);
