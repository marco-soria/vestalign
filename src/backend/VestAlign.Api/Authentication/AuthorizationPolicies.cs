using Microsoft.AspNetCore.Authorization;

namespace VestAlign.Api.Authentication;

/// <summary>Policy names and the claims they read (ADR-0006). Claims keep their JWT names (<c>MapInboundClaims = false</c>).</summary>
public static class AuthorizationPolicies
{
    /// <summary>Authenticated with the Api scope. Also the fallback policy for every endpoint that declares none.</summary>
    public const string ApiUser = "ApiUser";

    /// <summary><see cref="ApiUser"/> plus the <c>Catalog.Admin</c> app role (VA-D-022). Gates the admin endpoints.</summary>
    public const string CatalogAdmin = "CatalogAdmin";

    /// <summary>The delegated scope every access token must carry; fixed in code (FinGuard D-370). Entra puts it in <c>scp</c>.</summary>
    public const string RequiredScope = "access_as_user";

    public const string ScopeClaim = "scp";
    public const string RolesClaim = "roles";
    public const string CatalogAdminRole = "Catalog.Admin";

    /// <summary>Requires an authenticated user whose space-separated <c>scp</c> claim contains <see cref="RequiredScope"/>.</summary>
    public static AuthorizationPolicyBuilder RequireApiScope(this AuthorizationPolicyBuilder policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        return policy.RequireAuthenticatedUser().AddRequirements(new ApiScopeRequirement());
    }
}

/// <summary>The token carries <see cref="AuthorizationPolicies.RequiredScope"/> in its <c>scp</c> claim.</summary>
public sealed class ApiScopeRequirement : AuthorizationHandler<ApiScopeRequirement>, IAuthorizationRequirement
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ApiScopeRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        var scopes = context.User.FindAll(AuthorizationPolicies.ScopeClaim)
            .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (scopes.Contains(AuthorizationPolicies.RequiredScope, StringComparer.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
