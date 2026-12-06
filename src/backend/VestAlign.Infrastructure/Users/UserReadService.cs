using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Features.Users;
using VestAlign.Application.Features.Users.GetCurrentUser;
using VestAlign.Domain.Users;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Users;

internal sealed class UserReadService(VestAlignDbContext db, ICurrentUser currentUser) : IUserReadService
{
    public async Task<MeResponse?> GetCurrentAsync(CancellationToken cancellationToken)
    {
        if (await currentUser.GetUserIdAsync(cancellationToken) is not { } userId)
        {
            return null;
        }

        var isCatalogAdmin = currentUser.IsCatalogAdmin;
        return await db.Set<User>().AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new MeResponse(user.Id.Value, isCatalogAdmin, user.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
