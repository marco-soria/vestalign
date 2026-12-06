using VestAlign.Application.Features.Users.GetCurrentUser;

namespace VestAlign.Application.Features.Users.EnsureCurrentUser;

public enum ProvisioningOutcome
{
    Created,
    Existing,
}

public sealed record EnsureCurrentUserResponse(ProvisioningOutcome Outcome, MeResponse User);
