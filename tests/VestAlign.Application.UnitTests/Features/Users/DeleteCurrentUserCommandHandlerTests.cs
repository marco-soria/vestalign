using Microsoft.Extensions.Time.Testing;
using VestAlign.Application.Features.Users.DeleteCurrentUser;
using VestAlign.Application.Features.Users.EnsureCurrentUser;
using VestAlign.Domain.Users;

namespace VestAlign.Application.UnitTests.Features.Users;

public sealed class DeleteCurrentUserCommandHandlerTests
{
    private static readonly ExternalIdentity Identity = ExternalIdentity.Create("https://issuer/v2.0", "subject-1").Value;
    private static readonly ExternalIdentity Other = ExternalIdentity.Create("https://issuer/v2.0", "subject-2").Value;
    private readonly FakeUserRepository _users = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ProvisionedUser_DeletesOnlyThatUser()
    {
        var time = new FakeTimeProvider();
        _users.Rows[Identity] = User.Create(Identity, time.GetUtcNow());
        _users.Rows[Other] = User.Create(Other, time.GetUtcNow());

        var result = await new DeleteCurrentUserCommandHandler(new FakeCurrentUser(Identity), _users)
            .Handle(new DeleteCurrentUserCommand(), _ct);

        Assert.True(result.IsSuccess);
        Assert.Equal([Other], _users.Rows.Keys);
    }

    [Fact]
    public async Task Handle_NoSuchUser_Succeeds()
    {
        var result = await new DeleteCurrentUserCommandHandler(new FakeCurrentUser(Identity), _users)
            .Handle(new DeleteCurrentUserCommand(), _ct);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_NoIdentity_FailsWithNotAuthenticated()
    {
        var result = await new DeleteCurrentUserCommandHandler(new FakeCurrentUser(null), _users)
            .Handle(new DeleteCurrentUserCommand(), _ct);

        Assert.Equal(EnsureCurrentUserCommandHandler.NotAuthenticated, result.Error);
    }
}
