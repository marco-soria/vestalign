using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;
using VestAlign.Domain.Users;

namespace VestAlign.Application.Features.Users.GetCurrentUser;

/// <summary>Reads only; provisioning is <c>EnsureCurrentUser</c> (<c>POST /api/v1/me</c>).</summary>
public sealed class GetCurrentUserQueryHandler(IUserReadService users) : IQueryHandler<GetCurrentUserQuery, Result<MeResponse>>
{
    public async Task<Result<MeResponse>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken) =>
        await users.GetCurrentAsync(cancellationToken) is { } me ? me : User.NotProvisioned;
}
