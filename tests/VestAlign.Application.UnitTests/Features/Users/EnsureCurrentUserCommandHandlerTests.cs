using Microsoft.Extensions.Time.Testing;
using VestAlign.Application.Features.Users.EnsureCurrentUser;
using VestAlign.Domain.Users;

namespace VestAlign.Application.UnitTests.Features.Users;

public sealed class EnsureCurrentUserCommandHandlerTests
{
    private static readonly ExternalIdentity Identity = ExternalIdentity.Create("https://issuer/v2.0", "subject-1").Value;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero));
    private readonly FakeUserRepository _users = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_FirstCall_CreatesOneUser()
    {
        var result = await Handler(new FakeCurrentUser(Identity)).Handle(new EnsureCurrentUserCommand(), _ct);

        Assert.Equal(ProvisioningOutcome.Created, result.Value.Outcome);
        var row = Assert.Single(_users.Rows.Values);
        Assert.Equal(row.Id.Value, result.Value.User.UserId);
        Assert.Equal(_time.GetUtcNow(), result.Value.User.CreatedAt);
    }

    [Fact]
    public async Task Handle_SecondCall_ReturnsExistingSameUser()
    {
        var handler = Handler(new FakeCurrentUser(Identity));
        var first = await handler.Handle(new EnsureCurrentUserCommand(), _ct);
        _time.Advance(TimeSpan.FromMinutes(5));

        var second = await handler.Handle(new EnsureCurrentUserCommand(), _ct);

        Assert.Equal(ProvisioningOutcome.Existing, second.Value.Outcome);
        Assert.Equal(first.Value.User, second.Value.User);
        Assert.Single(_users.Rows);
    }

    [Fact]
    public async Task Handle_ConcurrentInsertWins_ReturnsExistingWinner()
    {
        var winner = User.Create(Identity, _time.GetUtcNow());
        _users.RaceWinner = winner;

        var result = await Handler(new FakeCurrentUser(Identity)).Handle(new EnsureCurrentUserCommand(), _ct);

        Assert.Equal(ProvisioningOutcome.Existing, result.Value.Outcome);
        Assert.Equal(winner.Id.Value, result.Value.User.UserId);
    }

    [Fact]
    public async Task Handle_CatalogAdmin_ReportsRoleFromToken()
    {
        var result = await Handler(new FakeCurrentUser(Identity, isCatalogAdmin: true)).Handle(new EnsureCurrentUserCommand(), _ct);

        Assert.True(result.Value.User.IsCatalogAdmin);
    }

    [Fact]
    public async Task Handle_NoIdentity_FailsWithNotAuthenticated()
    {
        var result = await Handler(new FakeCurrentUser(null)).Handle(new EnsureCurrentUserCommand(), _ct);

        Assert.Equal(EnsureCurrentUserCommandHandler.NotAuthenticated, result.Error);
        Assert.Empty(_users.Rows);
    }

    private EnsureCurrentUserCommandHandler Handler(FakeCurrentUser currentUser) => new(currentUser, _users, _time);
}
