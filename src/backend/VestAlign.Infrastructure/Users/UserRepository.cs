using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Features.Users;
using VestAlign.Domain.Users;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Users;

internal sealed class UserRepository(VestAlignDbContext db) : IUserRepository
{
    public Task<User?> FindAsync(ExternalIdentity externalIdentity, CancellationToken cancellationToken) =>
        db.Set<User>().SingleOrDefaultAsync(
            user => user.ExternalIdentity.Issuer == externalIdentity.Issuer
                && user.ExternalIdentity.Subject == externalIdentity.Subject,
            cancellationToken);

    /// <summary>
    /// Written at once, outside the unit of work: ON CONFLICT turns a concurrent first sign-in into "not inserted"
    /// instead of a unique violation that would fail the request.
    /// </summary>
    public async Task<bool> AddIfAbsentAsync(User user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        var inserted = await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO vestalign.users (id, issuer, subject, created_at)
            VALUES ({user.Id.Value}, {user.ExternalIdentity.Issuer}, {user.ExternalIdentity.Subject}, {user.CreatedAt})
            ON CONFLICT (issuer, subject) DO NOTHING
            """,
            cancellationToken);
        return inserted == 1;
    }

    /// <summary>
    /// Written at once, outside the unit of work, like <see cref="AddIfAbsentAsync"/>: a single DELETE is atomic with
    /// the ON DELETE CASCADE foreign keys of assessments and recommendations, and two concurrent calls both succeed.
    /// </summary>
    public Task DeleteAsync(ExternalIdentity externalIdentity, CancellationToken cancellationToken) =>
        db.Set<User>()
            .Where(user => user.ExternalIdentity.Issuer == externalIdentity.Issuer
                && user.ExternalIdentity.Subject == externalIdentity.Subject)
            .ExecuteDeleteAsync(cancellationToken);
}
