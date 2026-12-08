using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Features.Users;
using VestAlign.Application.Features.Users.GetCurrentUser;
using VestAlign.Domain.Users;

namespace VestAlign.Application.UnitTests.Features.Users;

internal sealed class FakeCurrentUser(ExternalIdentity? identity, bool isCatalogAdmin = false, UserId? userId = null) : ICurrentUser
{
    public bool IsAuthenticated => identity is not null;

    public ExternalIdentity? ExternalIdentity => identity;

    public bool IsCatalogAdmin => isCatalogAdmin;

    public Task<UserId?> GetUserIdAsync(CancellationToken cancellationToken) => Task.FromResult(userId);
}

/// <summary>In-memory users keyed by external identity, like the unique index.</summary>
internal sealed class FakeUserRepository : IUserRepository
{
    public Dictionary<ExternalIdentity, User> Rows { get; } = [];

    /// <summary>Simulates a concurrent request that inserts this user right before ours.</summary>
    public User? RaceWinner { get; set; }

    public Task<User?> FindAsync(ExternalIdentity externalIdentity, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.GetValueOrDefault(externalIdentity));

    public Task<bool> AddIfAbsentAsync(User user, CancellationToken cancellationToken)
    {
        if (RaceWinner is { } winner)
        {
            Rows[winner.ExternalIdentity] = winner;
        }

        return Task.FromResult(Rows.TryAdd(user.ExternalIdentity, user));
    }

    public Task DeleteAsync(ExternalIdentity externalIdentity, CancellationToken cancellationToken)
    {
        Rows.Remove(externalIdentity);
        return Task.CompletedTask;
    }
}

internal sealed class FakeUserReadService(MeResponse? me) : IUserReadService
{
    public Task<MeResponse?> GetCurrentAsync(CancellationToken cancellationToken) => Task.FromResult(me);
}
