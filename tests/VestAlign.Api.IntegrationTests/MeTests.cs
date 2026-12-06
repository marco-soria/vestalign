using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace VestAlign.Api.IntegrationTests;

// POST /api/v1/me provisions the signed-in user once (race-safe); GET /api/v1/me only reads. Every caller sees only
// its own user (ownership isolation). Rate limits are charged per user.
public sealed class MeTests(PostgresFixture postgres)
{
    private static readonly Uri MeUri = new("/api/v1/me", UriKind.Relative);

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetMe_NoToken_Returns401()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(MeUri, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMe_NotProvisioned_Returns404WithCode()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(NewObjectId()));

        using var response = await client.GetAsync(MeUri, _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("User.NotProvisioned", (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task PostMe_FirstThenAgain_Returns201Then200WithOneRow()
    {
        var objectId = NewObjectId();
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(objectId));

        using var created = await client.PostAsync(MeUri, null, _ct);
        using var existing = await client.PostAsync(MeUri, null, _ct);
        var first = await created.Content.ReadFromJsonAsync<JsonElement>(_ct);
        var second = await existing.Content.ReadFromJsonAsync<JsonElement>(_ct);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.OK), (created.StatusCode, existing.StatusCode));
        Assert.Equal("/api/v1/me", created.Headers.Location?.OriginalString);
        Assert.Equal(first.GetProperty("userId").GetGuid(), second.GetProperty("userId").GetGuid());
        Assert.False(first.GetProperty("isCatalogAdmin").GetBoolean());
        Assert.Equal(1, await RowsAsync(objectId));
    }

    [Fact]
    public async Task PostMe_ThenGetMe_ReturnsTheSameUser()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(NewObjectId()));

        using var created = await client.PostAsync(MeUri, null, _ct);
        var me = await client.GetFromJsonAsync<JsonElement>(MeUri, _ct);

        Assert.Equal((await created.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("userId").GetGuid(), me.GetProperty("userId").GetGuid());
        Assert.Equal(JsonValueKind.String, me.GetProperty("createdAt").ValueKind);
        // Nothing personal is returned: VestAlign stores no name or email.
        Assert.Equal(["userId", "isCatalogAdmin", "createdAt"], me.EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task PostMe_ConcurrentFirstCalls_CreateOneRow()
    {
        var objectId = NewObjectId();
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        var token = EntraTokens.CreateToken(objectId);
        var clients = Enumerable.Range(0, 8).Select(_ => EntraTokens.CreateClient(factory, token)).ToList();

        var responses = await Task.WhenAll(clients.Select(client => client.PostAsync(MeUri, null, _ct)));
        var ids = await Task.WhenAll(responses.Select(async r => (await r.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("userId").GetGuid()));

        Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.OK }));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(ids.Distinct());
        Assert.Equal(1, await RowsAsync(objectId));
        foreach (var response in responses)
        {
            response.Dispose();
        }

        clients.ForEach(client => client.Dispose());
    }

    [Fact]
    public async Task GetMe_TwoUsers_EachSeesOnlyItsOwnUser()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var clientA = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(NewObjectId()));
        using var clientB = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(NewObjectId()));
        using var createdA = await clientA.PostAsync(MeUri, null, _ct);
        using var createdB = await clientB.PostAsync(MeUri, null, _ct);
        var idA = (await createdA.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("userId").GetGuid();
        var idB = (await createdB.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("userId").GetGuid();

        // A query string naming the other user changes nothing: the owner comes from the token only.
        var seenByA = await clientA.GetFromJsonAsync<JsonElement>(new Uri($"{MeUri}?userId={idB}", UriKind.Relative), _ct);
        var seenByB = await clientB.GetFromJsonAsync<JsonElement>(MeUri, _ct);

        Assert.NotEqual(idA, idB);
        Assert.Equal(idA, seenByA.GetProperty("userId").GetGuid());
        Assert.Equal(idB, seenByB.GetProperty("userId").GetGuid());
    }

    [Fact]
    public async Task GetMe_CatalogAdminRole_ReportsAdmin()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(NewObjectId(), role: "Catalog.Admin"));
        using var _ = await client.PostAsync(MeUri, null, _ct);

        var me = await client.GetFromJsonAsync<JsonElement>(MeUri, _ct);

        Assert.True(me.GetProperty("isCatalogAdmin").GetBoolean());
    }

    [Fact]
    public async Task RateLimit_UserAExhaustsReads_UserBIsNotLimited()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString, builder =>
            builder.UseSetting("RateLimiting:ReadsPerMinute", "1"));
        using var userA = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(NewObjectId()));
        using var userB = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(NewObjectId()));

        using var first = await userA.GetAsync(MeUri, _ct);
        using var again = await userA.GetAsync(MeUri, _ct);
        using var other = await userB.GetAsync(MeUri, _ct);

        // Same client IP for all three (in-process test server): only the user partition tells A and B apart.
        Assert.Equal(
            (HttpStatusCode.NotFound, HttpStatusCode.TooManyRequests, HttpStatusCode.NotFound),
            (first.StatusCode, again.StatusCode, other.StatusCode));
    }

    private static string NewObjectId() => Guid.NewGuid().ToString();

    // Test-owned value (a GUID), never input.
    private Task<long> RowsAsync(string objectId) =>
        TestDatabase.ScalarAsync(postgres.ConnectionString, $"SELECT count(*) FROM vestalign.users WHERE subject = '{objectId}'", _ct);
}
