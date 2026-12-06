using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace VestAlign.Api.Authentication;

/// <summary>
/// Development-only token issuer (ADR-0006). The HMAC key is random per process and never written anywhere, so tokens
/// stop working when the Api restarts. Tokens are shaped like Entra's: <c>oid</c>, <c>scp</c> and, for admin, <c>roles</c>.
/// </summary>
public sealed class DevTokenIssuer
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private readonly JsonWebTokenHandler _handler = new();

    public SecurityKey SigningKey { get; } = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

    public DevToken CreateToken(DevIdentity identity, DateTimeOffset issuedAt)
    {
        ArgumentNullException.ThrowIfNull(identity);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, identity.ObjectId),
            new("oid", identity.ObjectId),
            // Same scope as Entra access tokens, so the scope policy behaves the same in development.
            new(AuthorizationPolicies.ScopeClaim, AuthorizationPolicies.RequiredScope),
        };
        if (identity.IsCatalogAdmin)
        {
            claims.Add(new Claim(AuthorizationPolicies.RolesClaim, AuthorizationPolicies.CatalogAdminRole));
        }

        var expiresAt = issuedAt + Lifetime;
        var accessToken = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = DevIdentities.Issuer,
            Audience = DevIdentities.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = issuedAt.UtcDateTime,
            NotBefore = issuedAt.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256),
        });

        return new DevToken(accessToken, expiresAt);
    }
}

public sealed record DevToken(string AccessToken, DateTimeOffset ExpiresAt);
