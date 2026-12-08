using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace VestAlign.Api.IntegrationTests;

// Release verification (contract row 15): anonymous, only the SHA, never cached, anonymous rate-limit policy. Test
// builds report "dev".
public sealed class VersionTests(PostgresFixture postgres)
{
    private static readonly Uri Version = new("/api/v1/version", UriKind.Relative);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetVersion_Anonymous_ReturnsOnlyTheShaWithNoStore()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Version, _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("""{"sha":"dev"}""", await response.Content.ReadAsStringAsync(_ct));
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task GetVersion_ProductionAnonymous_Returns200()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString,
            configure: builder => EntraTokens.UseEnvironment(builder, "Production"));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Version, _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"sha":"dev"}""", await response.Content.ReadAsStringAsync(_ct));
    }

    [Fact]
    public async Task GetVersion_OverTheAnonymousLimit_Returns429()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: builder =>
        {
            EntraTokens.UseEnvironment(builder, "Production");
            builder.UseSetting("RateLimiting:AnonymousPerMinute", "2");
        });
        using var client = factory.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            using var response = await client.GetAsync(Version, _ct);
            statuses.Add(response.StatusCode);
        }

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
    }

    [Fact]
    public async Task OpenApi_DocsEnabled_DescribesGetVersion()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: true);
        using var client = factory.CreateClient();

        using var document = JsonDocument.Parse(
            await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), _ct));

        var get = document.RootElement.GetProperty("paths").GetProperty("/api/v1/version").GetProperty("get");
        Assert.Equal("GetVersion", get.GetProperty("operationId").GetString());
        Assert.True(get.GetProperty("responses").TryGetProperty("200", out _));
        Assert.True(get.GetProperty("responses").TryGetProperty("429", out _));
    }
}
