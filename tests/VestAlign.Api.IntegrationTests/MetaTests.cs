using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Api.IntegrationTests;

public sealed class MetaTests(PostgresFixture postgres)
{
    private static readonly Uri Meta = new("/api/v1/meta", UriKind.Relative);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetMeta_Anonymous_Returns200WithTheExactDisclaimerAndCurrentPolicyVersion()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Meta, _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(_ct));
        Assert.Equal("v1", body.RootElement.GetProperty("apiVersion").GetString());
        Assert.Equal(Disclaimer.Text, body.RootElement.GetProperty("disclaimer").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("buildVersion").GetString()));
        Assert.Equal(SuitabilityPolicies.Current.Version, body.RootElement.GetProperty("suitabilityPolicyVersion").GetInt32());
    }

    [Fact]
    public async Task GetMeta_ProductionDefaults_21stCallInAMinuteIs429WithRetryAfter()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString,
            configure: builder => EntraTokens.UseEnvironment(builder, "Production"));
        using var client = factory.CreateClient();

        for (var i = 0; i < 20; i++)
        {
            using var allowed = await client.GetAsync(Meta, _ct);
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using var rejected = await client.GetAsync(Meta, _ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);
    }

    [Fact]
    public async Task PostMeta_WrongMethod_Returns405ProblemDetails()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(Meta, null, _ct);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task OpenApi_DocsEnabled_DescribesGetMeta()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: true);
        using var client = factory.CreateClient();

        using var document = JsonDocument.Parse(
            await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), _ct));

        var get = document.RootElement.GetProperty("paths").GetProperty("/api/v1/meta").GetProperty("get");
        Assert.Equal("GetMeta", get.GetProperty("operationId").GetString());
        Assert.True(get.GetProperty("responses").TryGetProperty("200", out _));
        Assert.True(get.GetProperty("responses").TryGetProperty("429", out _));
    }
}
