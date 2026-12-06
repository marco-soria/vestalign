using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace VestAlign.Api.Authentication;

/// <summary>
/// The fallback policy also runs for requests that match no endpoint, which would turn every unknown path (and
/// <c>/dev/token</c> outside Development) into 401 and a wrong method into 401 instead of 405. Those requests go on to
/// the 404, or to routing's 405 endpoint (the only endpoint without metadata; every mapped endpoint has some). The Api
/// serves nothing outside endpoints, so nothing is left unprotected, and every mapped endpoint is authorized as usual.
/// </summary>
internal sealed class UnmatchedRouteResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public Task HandleAsync(
        RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(context);
        return context.GetEndpoint() is null or { Metadata.Count: 0 } ? next(context) : _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
