namespace VestAlign.Domain.Users;

/// <summary>The VestAlign identifier of a user: the <c>owner_id</c> of every user-owned row (AGENTS.md rule 6).</summary>
public readonly record struct UserId(Guid Value)
{
    public static UserId New() => new(Guid.CreateVersion7());
}
