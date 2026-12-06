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
}
