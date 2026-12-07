using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using VestAlign.Api.Authentication;
using VestAlign.Application.Features.Catalog;

namespace VestAlign.Api.IntegrationTests;

// Activate / deactivate with ETag and If-Match (ADR-0004). The catalog is shared reference data, not user-owned: the
// authorization matrix stands in for the ownership-isolation case. Each test gets its own database (state changes).
public sealed class InstrumentStateTests(PostgresFixture postgres)
{
    private const string Ticker = "VTI";
    private const string DetailPath = $"/api/v1/instruments/{Ticker}";
    private const string AdminPath = $"/api/v1/admin/instruments/{Ticker}";
    private const string InvestorObjectId = "00000000-0000-4000-8000-0000000000c3";
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Deactivate_CurrentETag_Returns204WithNewETagAndListsItOnlyAsInactive()
    {
        await using var factory = await StartAsync();
        using var admin = Client(factory, admin: true);
        var etag = await ETagAsync(admin);
        Assert.Contains(Ticker, await CachedActiveTickersAsync(factory));

        using var response = await PostAsync(admin, "deactivate", etag);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(Ticker, await CachedActiveTickersAsync(factory));
        var newETag = response.Headers.ETag?.Tag;
        Assert.NotNull(newETag);
        Assert.NotEqual(etag, newETag);
        Assert.Equal(newETag, await ETagAsync(admin));
        Assert.DoesNotContain(Ticker, await TickersAsync(admin, "?pageSize=50"));
        Assert.Contains(Ticker, await TickersAsync(admin, "?pageSize=50&active=false"));
    }

    [Fact]
    public async Task Activate_AfterDeactivate_RestoresTheDefaultList()
    {
        await using var factory = await StartAsync();
        using var admin = Client(factory, admin: true);
        using var deactivated = await PostAsync(admin, "deactivate", await ETagAsync(admin));

        using var response = await PostAsync(admin, "activate", deactivated.Headers.ETag!.Tag);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(Ticker, await TickersAsync(admin, "?pageSize=50"));
        Assert.Empty(await TickersAsync(admin, "?active=false"));
    }

    [Fact]
    public async Task Activate_AlreadyActive_Returns204WithSameETag()
    {
        await using var factory = await StartAsync();
        using var admin = Client(factory, admin: true);
        var etag = await ETagAsync(admin);

        using var response = await PostAsync(admin, "activate", etag);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(etag, response.Headers.ETag?.Tag);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.PreconditionRequired, "Instrument.VersionRequired")]
    [InlineData("\"1\"", HttpStatusCode.PreconditionFailed, "Instrument.VersionMismatch")]
    [InlineData("*", HttpStatusCode.PreconditionFailed, "Instrument.VersionMismatch")]
    public async Task Deactivate_MissingOrStaleIfMatch_RejectsWithCodeAndChangesNothing(string? ifMatch, HttpStatusCode status, string code)
    {
        await using var factory = await StartAsync();
        using var admin = Client(factory, admin: true);
        var etag = await ETagAsync(admin);

        using var response = await PostAsync(admin, "deactivate", ifMatch);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
        Assert.Equal(etag, await ETagAsync(admin));
    }

    [Fact]
    public async Task Deactivate_StaleETagAfterAnotherChange_Returns412()
    {
        await using var factory = await StartAsync();
        using var admin = Client(factory, admin: true);
        var etag = await ETagAsync(admin);
        using var first = await PostAsync(admin, "deactivate", etag);

        using var second = await PostAsync(admin, "deactivate", etag);

        Assert.Equal(HttpStatusCode.PreconditionFailed, second.StatusCode);
    }

    [Fact]
    public async Task Deactivate_TwoConcurrentRequestsWithSameETag_OneSucceedsOneGets412()
    {
        await using var factory = await StartAsync();
        using var admin = Client(factory, admin: true);
        var etag = await ETagAsync(admin);

        var responses = await Task.WhenAll(PostAsync(admin, "deactivate", etag), PostAsync(admin, "deactivate", etag));

        Assert.Equal(
            [HttpStatusCode.NoContent, HttpStatusCode.PreconditionFailed],
            responses.Select(r => r.StatusCode).Order());
        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    [Fact]
    public async Task AuthorizationMatrix_InvestorAnonymousUnknown_GetExpectedStatuses()
    {
        await using var factory = await StartAsync();
        using var admin = Client(factory, admin: true);
        using var investor = Client(factory, admin: false);
        using var anonymous = factory.CreateClient();
        var etag = await ETagAsync(admin);

        using var forbidden = await PostAsync(investor, "deactivate", etag);
        using var unauthorized = await PostAsync(anonymous, "activate", etag);
        using var unknown = await admin.SendAsync(Post("/api/v1/admin/instruments/VTSAX/deactivate", etag), _ct);

        Assert.Equal(
            (HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized, HttpStatusCode.NotFound),
            (forbidden.StatusCode, unauthorized.StatusCode, unknown.StatusCode));
        Assert.Equal(etag, await ETagAsync(admin));
    }

    private async Task<VestAlignApiFactory> StartAsync()
    {
        var factory = EntraTokens.CreateFactory(await TestDatabase.CreateAsync(postgres.ConnectionString, _ct));
        factory.CreateClient().Dispose(); // starts the host: migrations and the catalog import run before the first request
        return factory;
    }

    private static HttpClient Client(VestAlignApiFactory factory, bool admin) =>
        EntraTokens.CreateClient(factory, EntraTokens.CreateToken(
            admin ? DevIdentities.Admin.ObjectId : InvestorObjectId,
            role: admin ? AuthorizationPolicies.CatalogAdminRole : null));

    private async Task<string> ETagAsync(HttpClient client)
    {
        using var response = await client.GetAsync(new Uri(DetailPath, UriKind.Relative), _ct);
        response.EnsureSuccessStatusCode();
        return response.Headers.ETag!.Tag;
    }

    private Task<HttpResponseMessage> PostAsync(HttpClient client, string action, string? ifMatch) =>
        client.SendAsync(Post($"{AdminPath}/{action}", ifMatch), _ct);

    private static HttpRequestMessage Post(string path, string? ifMatch)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative));
        if (ifMatch is not null)
        {
            request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        }

        return request;
    }

    private async Task<string[]> CachedActiveTickersAsync(VestAlignApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var active = await scope.ServiceProvider.GetRequiredService<ICatalogCache>().GetActiveAsync(_ct);
        return [.. active.Select(i => i.Ticker)];
    }

    private async Task<string[]> TickersAsync(HttpClient client, string query)
    {
        var page = await client.GetFromJsonAsync<JsonElement>(new Uri("/api/v1/instruments" + query, UriKind.Relative), _ct);
        return [.. page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("ticker").GetString()!)];
    }
}
