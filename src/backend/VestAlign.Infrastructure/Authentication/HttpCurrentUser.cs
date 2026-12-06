using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Domain.Users;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Authentication;

/// <summary>
/// The caller from the validated token (<c>MapInboundClaims = false</c>, so claims keep their JWT names): <c>iss</c>
/// and <c>oid</c> form the external identity, <c>roles</c> carries <c>Catalog.Admin</c>. Scoped: one per request.
/// </summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor, VestAlignDbContext db) : ICurrentUser
{
    public const string IssuerClaim = "iss";
    public const string ObjectIdClaim = "oid";
    public const string RolesClaim = "roles";
    public const string CatalogAdminRole = "Catalog.Admin";

    private bool _resolved;
    private UserId? _userId;

    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public ExternalIdentity? ExternalIdentity =>
        Principal is { Identity.IsAuthenticated: true } principal
        && Domain.Users.ExternalIdentity.Create(principal.FindFirstValue(IssuerClaim), principal.FindFirstValue(ObjectIdClaim))
            is { IsSuccess: true } identity
            ? identity.Value
            : null;

    public bool IsCatalogAdmin => Principal is { Identity.IsAuthenticated: true } principal && principal.HasClaim(RolesClaim, CatalogAdminRole);

    public async Task<UserId?> GetUserIdAsync(CancellationToken cancellationToken)
    {
        if (!_resolved && ExternalIdentity is { } identity)
        {
            _userId = await db.Set<User>().AsNoTracking()
                .Where(user => user.ExternalIdentity.Issuer == identity.Issuer && user.ExternalIdentity.Subject == identity.Subject)
                .Select(user => (UserId?)user.Id)
                .SingleOrDefaultAsync(cancellationToken);
            // Cache only a found id: a user provisioned later in the same request is still found.
            _resolved = _userId is not null;
        }

        return _userId;
    }
}
