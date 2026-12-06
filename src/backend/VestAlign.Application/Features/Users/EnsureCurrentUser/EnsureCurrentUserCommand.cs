using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Users.EnsureCurrentUser;

/// <summary>Provisions the signed-in user on first sign-in; idempotent. No input: the identity comes from the token.</summary>
public sealed record EnsureCurrentUserCommand : ICommand<Result<EnsureCurrentUserResponse>>;
