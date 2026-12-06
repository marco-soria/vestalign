namespace VestAlign.Application.Features.Users.GetCurrentUser;

/// <summary>The current user: no name or email, which VestAlign never stores.</summary>
public sealed record MeResponse(Guid UserId, bool IsCatalogAdmin, DateTimeOffset CreatedAt);
