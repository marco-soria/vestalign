using VestAlign.Domain.Users;

namespace VestAlign.Domain.UnitTests.Users;

public sealed class UserTests
{
    private static readonly ExternalIdentity Identity = ExternalIdentity.Create("https://issuer/v2.0", "subject-1").Value;
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidIdentity_SetsIdentityTimeAndNewId()
    {
        var user = User.Create(Identity, Now);

        Assert.Equal(Identity, user.ExternalIdentity);
        Assert.Equal(Now, user.CreatedAt);
        Assert.NotEqual(Guid.Empty, user.Id.Value);
        Assert.Empty(user.DomainEvents);
    }

    [Fact]
    public void Create_TwoUsers_GetDifferentIds()
    {
        Assert.NotEqual(User.Create(Identity, Now).Id, User.Create(Identity, Now).Id);
    }

    [Fact]
    public void Create_NullIdentity_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => User.Create(null!, Now));
    }
}
