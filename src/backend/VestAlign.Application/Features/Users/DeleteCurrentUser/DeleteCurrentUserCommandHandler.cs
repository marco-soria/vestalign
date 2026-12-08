using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Users.EnsureCurrentUser;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Users.DeleteCurrentUser;

public sealed class DeleteCurrentUserCommandHandler(ICurrentUser currentUser, IUserRepository users)
    : ICommandHandler<DeleteCurrentUserCommand, Result>
{
    public async Task<Result> Handle(DeleteCurrentUserCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.ExternalIdentity is not { } identity)
        {
            return EnsureCurrentUserCommandHandler.NotAuthenticated;
        }

        // Nothing to delete (never provisioned, or already deleted) is success too: a second call is 204.
        await users.DeleteAsync(identity, cancellationToken);
        return Result.Success();
    }
}
