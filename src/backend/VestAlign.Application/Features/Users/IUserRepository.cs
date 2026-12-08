using VestAlign.Domain.Users;

namespace VestAlign.Application.Features.Users;

/// <summary>Writes of the <see cref="User"/> aggregate.</summary>
public interface IUserRepository
{
    Task<User?> FindAsync(ExternalIdentity externalIdentity, CancellationToken cancellationToken);

    /// <summary>
    /// Inserts the user unless one with the same external identity exists, immediately and race-safe. False when a
    /// concurrent first sign-in won: read the existing row with <see cref="FindAsync"/>.
    /// </summary>
    Task<bool> AddIfAbsentAsync(User user, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the user with this external identity, immediately and in one statement: the database cascades to the
    /// user's assessments and recommendations, so the whole deletion is one transaction. No row is not an error.
    /// </summary>
    Task DeleteAsync(ExternalIdentity externalIdentity, CancellationToken cancellationToken);
}
