using VestAlign.Api.Http;
using VestAlign.Api.RequestProtection;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Users.DeleteCurrentUser;
using VestAlign.Application.Features.Users.EnsureCurrentUser;
using VestAlign.Application.Features.Users.GetCurrentUser;

namespace VestAlign.Api.Endpoints;

internal static class MeEndpoints
{
    public const string Path = "/me";

    public static RouteGroupBuilder MapMeEndpoints(this RouteGroupBuilder v1)
    {
        var me = v1.MapGroup(Path)
            .WithTags("Users")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        me.MapPost(string.Empty, async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new EnsureCurrentUserCommand(), cancellationToken)).ToHttpResult(response =>
                    response.Outcome == ProvisioningOutcome.Created
                        ? TypedResults.Created(ApiRoutes.V1Prefix + Path, response.User)
                        : TypedResults.Ok(response.User)))
            .WithName("EnsureCurrentUser")
            .WithSummary("Provisions the signed-in user on first sign-in (201 with Location); 200 when it already exists.")
            .Produces<MeResponse>(StatusCodes.Status201Created)
            .Produces<MeResponse>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        me.MapGet(string.Empty, async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetCurrentUserQuery(), cancellationToken)).ToHttpResult())
            .WithName("GetCurrentUser")
            .WithSummary("The signed-in user; 404 User.NotProvisioned until POST /api/v1/me has run.")
            .Produces<MeResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Reads);

        me.MapDelete(string.Empty, async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new DeleteCurrentUserCommand(), cancellationToken)).ToHttpResult())
            .WithName("DeleteCurrentUser")
            .WithSummary("Deletes the signed-in user's answers, risk profiles and recommendations (204, also when nothing is "
                + "left). The sign-in account is not touched: POST /api/v1/me afterwards provisions a fresh user.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Assessments);
        return v1;
    }
}
