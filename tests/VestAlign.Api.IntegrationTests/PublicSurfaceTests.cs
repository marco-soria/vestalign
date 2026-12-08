using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VestAlign.Api.Authentication;

namespace VestAlign.Api.IntegrationTests;

// Every mapped endpoint is anonymous by an explicit decision (.claude/rules/backend.md) or requires a signed-in user;
// admin endpoints require Catalog.Admin. A new endpoint without a decision fails here.
public sealed class PublicSurfaceTests(PostgresFixture postgres)
{
    // Anonymous in every environment: probes, the version (contract row 15), the disclaimer and the published rules.
    private static readonly string[] AnonymousEverywhere =
        ["/health", "/alive", "/api/v1/meta", "/api/v1/methodology", "/api/v1/version"];

    // Anonymous, and mapped only in Development: the development sign-in (ADR-0006) and the API docs with Scalar's assets.
    private static readonly string[] AnonymousDevelopmentOnly =
    [
        "/dev/token", "/openapi/{documentName}.json", "/scalar/{documentName?}",
        "/scalar/scalar.js", "/scalar/scalar.aspnetcore.js", "/scalar/favicon.svg",
    ];

    private const string AdminPrefix = "/api/v1/admin/";

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Endpoints_Development_AreAnonymousOnlyByDecisionAndAdminOnlyForCatalogAdmin()
    {
        // Development with the docs on maps every endpoint the Api can expose.
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: true);
        using var _ = factory.CreateClient();
        var endpoints = Endpoints(factory);

        var undecided = endpoints
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText!)
            .Where(pattern => !AnonymousEverywhere.Contains(pattern) && !AnonymousDevelopmentOnly.Contains(pattern))
            .Distinct()
            .ToList();
        var admin = endpoints.Where(e => e.RoutePattern.RawText!.StartsWith(AdminPrefix, StringComparison.Ordinal)).ToList();

        Assert.Empty(undecided);
        Assert.Equal(AnonymousEverywhere.Concat(AnonymousDevelopmentOnly).Order(), AnonymousPatterns(endpoints));
        Assert.NotEmpty(admin);
        Assert.All(admin, e => Assert.Contains(
            e.Metadata.GetOrderedMetadata<IAuthorizeData>(), data => data.Policy == AuthorizationPolicies.CatalogAdmin));
        // Everything else falls back to the signed-in-user policy.
        var fallback = factory.Services.GetRequiredService<IOptions<AuthorizationOptions>>().Value.FallbackPolicy;
        Assert.NotNull(fallback);
        Assert.Contains(fallback.Requirements, r => r is DenyAnonymousAuthorizationRequirement);
    }

    [Fact]
    public async Task Endpoints_Production_ExposeOnlyTheAnonymousEverywhereSet()
    {
        // The environment's own configuration decides about the docs, as in Compose.
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: null,
            configure: builder => EntraTokens.UseEnvironment(builder, "Production"));
        using var _ = factory.CreateClient();

        Assert.Equal(AnonymousEverywhere.Order(), AnonymousPatterns(Endpoints(factory)));
    }

    [Theory]
    [InlineData("/scalar")]
    [InlineData("/scalar/v1")]
    [InlineData("/openapi/v1.json")]
    public async Task ApiDocs_Production_Return404(string path)
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: null,
            configure: builder => EntraTokens.UseEnvironment(builder, "Production"));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DevToken_ProductionWithItsOwnConfiguration_Returns404()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: null,
            configure: builder => EntraTokens.UseEnvironment(builder, "Production"));
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(
            new Uri("/dev/token", UriKind.Relative), new StringContent("""{"user":"admin"}""", System.Text.Encoding.UTF8, "application/json"), _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static List<RouteEndpoint> Endpoints(VestAlignApiFactory factory) =>
        [.. factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()];

    private static IEnumerable<string> AnonymousPatterns(IEnumerable<RouteEndpoint> endpoints) => endpoints
        .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        .Select(e => e.RoutePattern.RawText!)
        .Distinct()
        .Order();
}
