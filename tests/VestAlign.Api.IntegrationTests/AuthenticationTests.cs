using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using VestAlign.Api.Authentication;

namespace VestAlign.Api.IntegrationTests;

// ADR-0006: Entra-shaped token validation (issuer from metadata, audience = API client id, signature, lifetime, scope),
// the CatalogAdmin policy and the anonymous endpoints.
public sealed class AuthenticationTests(PostgresFixture postgres)
{
    private const string ObjectId = "00000000-0000-4000-8000-0000000000b1";
    private const string DevTokenPath = "/dev/token";
    private static readonly Uri UserProbe = new(AuthProbe.UserPath, UriKind.Relative);
    private static readonly Uri AdminProbe = new(AuthProbe.AdminPath, UriKind.Relative);

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    [InlineData("/api/v1/meta")]
    public async Task AnonymousEndpoint_NoToken_Returns200(string path)
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_NoToken_Returns401()
    {
        await using var factory = Entra();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(UserProbe, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_ValidToken_Returns200()
    {
        await using var factory = Entra();
        using var client = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(ObjectId));

        using var response = await client.GetAsync(UserProbe, _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("wrong-audience")]
    [InlineData("wrong-issuer")]
    [InlineData("expired")]
    [InlineData("unsigned")]
    public async Task ProtectedEndpoint_InvalidToken_Returns401(string defect)
    {
        var token = defect switch
        {
            "wrong-audience" => EntraTokens.CreateToken(ObjectId, audience: "00000000-0000-4000-8000-0000000000ff"),
            "wrong-issuer" => EntraTokens.CreateToken(ObjectId, issuer: "https://login.microsoftonline.com/other/v2.0"),
            "expired" => EntraTokens.CreateToken(ObjectId, expires: DateTime.UtcNow.AddHours(-1)),
            "unsigned" => EntraTokens.CreateToken(ObjectId, signed: false),
            _ => throw new ArgumentOutOfRangeException(nameof(defect)),
        };
        await using var factory = Entra();
        using var client = EntraTokens.CreateClient(factory, token);

        using var response = await client.GetAsync(UserProbe, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("openid profile")]
    public async Task ProtectedEndpoint_TokenWithoutApiScope_Returns403(string? scope)
    {
        await using var factory = Entra();
        using var client = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(ObjectId, scope: scope));

        using var response = await client.GetAsync(UserProbe, _ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(AuthorizationPolicies.CatalogAdminRole, HttpStatusCode.OK)]
    [InlineData("Catalog.Reader", HttpStatusCode.Forbidden)]
    [InlineData(null, HttpStatusCode.Forbidden)]
    public async Task CatalogAdminPolicy_Role_DecidesAccess(string? role, HttpStatusCode expected)
    {
        await using var factory = Entra();
        using var client = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(ObjectId, role: role));

        using var response = await client.GetAsync(AdminProbe, _ct);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task CatalogAdminPolicy_RoleWithoutApiScope_Returns403()
    {
        await using var factory = Entra();
        using var client = EntraTokens.CreateClient(
            factory, EntraTokens.CreateToken(ObjectId, scope: null, role: AuthorizationPolicies.CatalogAdminRole));

        using var response = await client.GetAsync(AdminProbe, _ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UnknownRoute_NoToken_Returns404()
    {
        await using var factory = Entra();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/nothing-here", UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("investor", HttpStatusCode.Forbidden)]
    [InlineData("admin", HttpStatusCode.OK)]
    public async Task DevToken_Development_IssuesTokenTheApiAccepts(string user, HttpStatusCode adminProbe)
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: AuthProbe.Map);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await DevTokenAsync(client, user));

        using var userResponse = await client.GetAsync(UserProbe, _ct);
        using var adminResponse = await client.GetAsync(AdminProbe, _ct);

        Assert.Equal((HttpStatusCode.OK, adminProbe), (userResponse.StatusCode, adminResponse.StatusCode));
    }

    [Fact]
    public async Task DevToken_UnknownUser_Returns400WithCode()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(new Uri(DevTokenPath, UriKind.Relative), new { user = "mallory" }, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("DevAuth.User.Unknown", await response.Content.ReadAsStringAsync(_ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DevToken_AuthorityConfiguredInDevelopment_Returns404()
    {
        await using var factory = Entra();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(new Uri(DevTokenPath, UriKind.Relative), new { user = "investor" }, _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DevToken_Production_Returns404()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: builder =>
            EntraTokens.UseEnvironment(builder, "Production"));
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(new Uri(DevTokenPath, UriKind.Relative), new { user = "investor" }, _ct);
        var body = await response.Content.ReadAsStringAsync(_ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("accessToken", body, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task Startup_NoAuthorityOutsideDevelopment_RefusesToStart(string environment)
    {
        // No authority outside Development is how dev auth would be "configured" there: the Api must not start.
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: builder =>
        {
            builder.UseEnvironment(environment);
            VestAlignApiFactory.WithoutStartupMigration(builder);
        });

        var error = Assert.Throws<InvalidOperationException>(() => factory.Server);

        Assert.Contains("'Authentication:Schemes:Bearer:Authority' is missing", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Authentication:Schemes:Bearer:Audience", "")]
    [InlineData("Authentication:Schemes:Bearer:Audience", "00000000-0000-4000-8000-0000000000a1\r\n")]
    public async Task Startup_BadAudience_RefusesToStart(string key, string value)
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString, builder => builder.UseSetting(key, value));

        var error = Assert.Throws<InvalidOperationException>(() => factory.Server);

        Assert.Contains($"'{key}'", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("0000000000a1", error.Message, StringComparison.Ordinal);
    }

    private VestAlignApiFactory Entra() => EntraTokens.CreateFactory(postgres.ConnectionString, AuthProbe.Map);

    private async Task<string> DevTokenAsync(HttpClient client, string user)
    {
        using var response = await client.PostAsJsonAsync(new Uri(DevTokenPath, UriKind.Relative), new { user }, _ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);
        return body.GetProperty("accessToken").GetString()!;
    }
}
