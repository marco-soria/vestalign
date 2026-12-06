using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Users.GetCurrentUser;

public sealed record GetCurrentUserQuery : IQuery<Result<MeResponse>>;
