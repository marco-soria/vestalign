using VestAlign.Domain.Users;

namespace VestAlign.Application.Abstractions.Authentication;

/// <summary>
/// The signed-in user of the current request. Repositories and read services filter by <see cref="GetUserIdAsync"/>,
/// never by a value from the request (AGENTS.md rule 6).
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>The token's issuer and <c>oid</c>; null when unauthenticated or when the token lacks them.</summary>
    ExternalIdentity? ExternalIdentity { get; }

    /// <summary>The token carries the <c>Catalog.Admin</c> app role.</summary>
    bool IsCatalogAdmin { get; }

    /// <summary>The provisioned user's id, looked up once per request; null when the user is not provisioned.</summary>
    Task<UserId?> GetUserIdAsync(CancellationToken cancellationToken);
}
