using VestAlign.Application.Features.Users.GetCurrentUser;

namespace VestAlign.Application.Features.Users;

/// <summary>Reads of the current user, owner taken from <c>ICurrentUser</c>.</summary>
public interface IUserReadService
{
    /// <summary>The current user, or null when not provisioned.</summary>
    Task<MeResponse?> GetCurrentAsync(CancellationToken cancellationToken);
}
