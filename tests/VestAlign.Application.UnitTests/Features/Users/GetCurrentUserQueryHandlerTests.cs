using VestAlign.Application.Features.Users.GetCurrentUser;
using VestAlign.Domain.Users;

namespace VestAlign.Application.UnitTests.Features.Users;

public sealed class GetCurrentUserQueryHandlerTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_NotProvisioned_FailsWithUserNotProvisioned()
    {
        var result = await new GetCurrentUserQueryHandler(new FakeUserReadService(null)).Handle(new GetCurrentUserQuery(), _ct);

        Assert.Equal(User.NotProvisioned, result.Error);
        Assert.Equal("User.NotProvisioned", result.Error!.Code);
    }

    [Fact]
    public async Task Handle_Provisioned_ReturnsTheUser()
    {
        var me = new MeResponse(Guid.CreateVersion7(), false, DateTimeOffset.UnixEpoch);

        var result = await new GetCurrentUserQueryHandler(new FakeUserReadService(me)).Handle(new GetCurrentUserQuery(), _ct);

        Assert.Equal(me, result.Value);
    }
}
