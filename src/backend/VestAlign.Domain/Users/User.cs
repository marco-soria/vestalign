using VestAlign.Domain.Common;

namespace VestAlign.Domain.Users;

/// <summary>
/// A signed-in person, provisioned on first sign-in (ADR-0006). Only the external identity and the creation time are
/// stored: no name, no email, no claims. No domain events yet (VA-D-071).
/// </summary>
public sealed class User : AggregateRoot
{
    public static readonly Error NotProvisioned =
        Error.NotFound("User.NotProvisioned", "The signed-in user is not provisioned yet.");

    private User(UserId id, ExternalIdentity externalIdentity, DateTimeOffset createdAt)
    {
        Id = id;
        ExternalIdentity = externalIdentity;
        CreatedAt = createdAt;
    }

#pragma warning disable CS8618 // EF Core materialises through this constructor and sets every property.
    private User()
    {
    }
#pragma warning restore CS8618

    public UserId Id { get; private set; }

    public ExternalIdentity ExternalIdentity { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static User Create(ExternalIdentity externalIdentity, DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(externalIdentity);
        return new User(UserId.New(), externalIdentity, createdAt);
    }
}
