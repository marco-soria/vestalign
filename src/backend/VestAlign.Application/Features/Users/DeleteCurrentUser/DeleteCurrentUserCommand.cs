using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Users.DeleteCurrentUser;

/// <summary>
/// Deletes the signed-in user's row with every assessment and recommendation; idempotent. No input: the identity comes
/// from the token. The Entra account is not touched: signing in again provisions a fresh user.
/// </summary>
public sealed record DeleteCurrentUserCommand : ICommand<Result>;
