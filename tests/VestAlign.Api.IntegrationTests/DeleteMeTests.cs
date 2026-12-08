using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// DELETE /api/v1/me removes the caller's user row, assessments and recommendations, and nothing of anyone else's.
public sealed class DeleteMeTests(PostgresFixture postgres)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task DeleteMe_TwoUsersWithData_RemovesOnlyTheCallersRows()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        var (clientA, userA, _) = await UserWithRecommendationAsync(factory);
        var (clientB, userB, assessmentB) = await UserWithRecommendationAsync(factory);

        using var deleted = await clientA.DeleteAsync(MeUri, _ct);
        using var readB = await clientB.GetAsync(RecommendationUri(assessmentB), _ct);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal((0, 0, 0), await RowsAsync(userA));
        Assert.Equal((1, 1, 1), await RowsAsync(userB));
        Assert.Equal(HttpStatusCode.OK, readB.StatusCode);
        clientA.Dispose();
        clientB.Dispose();
    }

    [Fact]
    public async Task DeleteMe_SecondCall_Returns204Again()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        var (client, userId, _) = await UserWithRecommendationAsync(factory);

        using var first = await client.DeleteAsync(MeUri, _ct);
        using var second = await client.DeleteAsync(MeUri, _ct);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (first.StatusCode, second.StatusCode));
        Assert.Equal((0, 0, 0), await RowsAsync(userId));
        client.Dispose();
    }

    [Fact]
    public async Task DeleteMe_NeverProvisioned_Returns204()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct, provisioned: false);

        using var response = await client.DeleteAsync(MeUri, _ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task DeleteMe_NoToken_Returns401()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.DeleteAsync(MeUri, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteMe_ThenPostMe_ProvisionsAFreshUserWithEmptyHistory()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        var (client, oldId, _) = await UserWithRecommendationAsync(factory);

        using var deleted = await client.DeleteAsync(MeUri, _ct);
        using var provisioned = await client.PostAsync(MeUri, null, _ct);
        var newId = (await provisioned.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("userId").GetGuid();
        var history = await client.GetFromJsonAsync<JsonElement>(AssessmentsUri, _ct);
        using var current = await client.GetAsync(CurrentUri, _ct);

        Assert.Equal(HttpStatusCode.Created, provisioned.StatusCode);
        Assert.NotEqual(oldId, newId);
        Assert.Equal(0, history.GetProperty("totalCount").GetInt32());
        Assert.Empty(history.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, current.StatusCode);
        client.Dispose();
    }

    [Fact]
    public async Task Schema_EveryForeignKeyToUsers_CascadesOnDelete()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var _ = factory.CreateClient(); // starts the host, so the migrations have run

        // confdeltype 'c' = ON DELETE CASCADE. A new column pointing at users (an audit "changed by", for example) must
        // decide what deleting that user does, or this test fails.
        var referencing = await ScalarAsync(
            "SELECT count(*) FROM pg_constraint WHERE contype = 'f' AND confrelid = 'vestalign.users'::regclass");
        var notCascading = await ScalarAsync(
            "SELECT count(*) FROM pg_constraint WHERE contype = 'f' AND confrelid = 'vestalign.users'::regclass AND confdeltype <> 'c'");

        Assert.Equal((2, 0), (referencing, notCascading));
    }

    private static Uri RecommendationUri(Guid assessmentId) =>
        new($"/api/v1/assessments/{assessmentId}/recommendation", UriKind.Relative);

    private async Task<(HttpClient Client, Guid UserId, Guid AssessmentId)> UserWithRecommendationAsync(VestAlignApiFactory factory)
    {
        var client = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(Guid.NewGuid().ToString()));
        using var provisioned = await client.PostAsync(MeUri, null, _ct);
        var userId = (await provisioned.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("userId").GetGuid();
        var assessmentId = (await SubmitCreatedAsync(client, Balanced, _ct)).GetProperty("id").GetGuid();
        using var recommendation = await client.PostAsync(RecommendationUri(assessmentId), null, _ct);
        Assert.Equal(HttpStatusCode.Created, recommendation.StatusCode);
        return (client, userId, assessmentId);
    }

    private async Task<(long Users, long Assessments, long Recommendations)> RowsAsync(Guid userId) =>
        (await ScalarAsync($"SELECT count(*) FROM vestalign.users WHERE id = '{userId}'"),
            await ScalarAsync($"SELECT count(*) FROM vestalign.assessments WHERE owner_id = '{userId}'"),
            await ScalarAsync($"SELECT count(*) FROM vestalign.recommendations WHERE owner_id = '{userId}'"));

    // Test-owned values (GUIDs), never input.
    private Task<long> ScalarAsync(string sql) => TestDatabase.ScalarAsync(postgres.ConnectionString, sql, _ct);
}
