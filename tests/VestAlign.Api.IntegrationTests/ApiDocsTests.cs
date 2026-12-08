using System.Net;
using System.Text.Json;

namespace VestAlign.Api.IntegrationTests;

public sealed class ApiDocsTests(PostgresFixture postgres)
{
    private static readonly Uri OpenApiDocument = new("/openapi/v1.json", UriKind.Relative);
    private static readonly Uri Scalar = new("/scalar", UriKind.Relative);

    [Fact]
    public async Task OpenApi_DocsDisabled_Returns404()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(OpenApiDocument, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Scalar_DocsDisabled_Returns404()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Scalar, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OpenApi_DocsEnabled_ReturnsV1Document()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(OpenApiDocument, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var info = document.RootElement.GetProperty("info");
        Assert.Equal("VestAlign API", info.GetProperty("title").GetString());
        Assert.Equal("v1", info.GetProperty("version").GetString());
    }

    [Fact]
    public async Task OpenApi_RecommendationResponse_DescribesTheNarrative()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: true);
        using var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync(OpenApiDocument, TestContext.Current.CancellationToken));

        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");
        Assert.Contains("narrative", schemas.GetProperty("RecommendationResponse").GetProperty("required").EnumerateArray().Select(e => e.GetString()));
        var narrative = schemas.GetProperty("NarrativeResponse").GetProperty("properties");
        Assert.Equal(["templateVersion", "paragraphs", "context"], narrative.EnumerateObject().Select(p => p.Name));
        var context = schemas.GetProperty("NarrativeContext");
        Assert.Equal(["text", "model", "catalogVersion", "reviewedOn"], context.GetProperty("properties").EnumerateObject().Select(p => p.Name));
        Assert.Equal(["text", "model", "catalogVersion", "reviewedOn"], context.GetProperty("required").EnumerateArray().Select(e => e.GetString()));
    }
}
