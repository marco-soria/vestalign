using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Users.GetCurrentUser;
using VestAlign.Domain.Common;
using VestAlign.Domain.Users;

namespace VestAlign.Application.Features.Users.EnsureCurrentUser;

public sealed class EnsureCurrentUserCommandHandler(ICurrentUser currentUser, IUserRepository users, TimeProvider timeProvider)
    : ICommandHandler<EnsureCurrentUserCommand, Result<EnsureCurrentUserResponse>>
{
    public static readonly Error NotAuthenticated =
        Error.Unauthorized("User.NotAuthenticated", "The request carries no usable identity.");

    public async Task<Result<EnsureCurrentUserResponse>> Handle(
        EnsureCurrentUserCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.ExternalIdentity is not { } identity)
        {
            return NotAuthenticated;
        }

        if (await users.FindAsync(identity, cancellationToken) is { } existing)
        {
            return Respond(ProvisioningOutcome.Existing, existing);
        }

        var user = User.Create(identity, timeProvider.GetUtcNow());
        if (await users.AddIfAbsentAsync(user, cancellationToken))
        {
            return Respond(ProvisioningOutcome.Created, user);
        }

        // A concurrent first sign-in inserted the row between the lookup and the insert.
        var winner = await users.FindAsync(identity, cancellationToken)
            ?? throw new InvalidOperationException("The user row vanished after a conflicting insert.");
        return Respond(ProvisioningOutcome.Existing, winner);
    }

    private EnsureCurrentUserResponse Respond(ProvisioningOutcome outcome, User user) =>
        new(outcome, new MeResponse(user.Id.Value, currentUser.IsCatalogAdmin, user.CreatedAt));
}
