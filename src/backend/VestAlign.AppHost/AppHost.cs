using VestAlign.Shared;

var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL 18 with pgvector (VA-R-005), pinned by digest in src/backend/Shared/PostgresImage.cs, the one place the
// integration tests read it from too.
var postgres = builder.AddPostgres("postgres")
    .WithImage(PostgresImage.Image, PostgresImage.Tag)
    .WithImageSHA256(PostgresImage.Sha256)
    .WithDataVolume("vestalign-postgres-data");

// Connection name shared with the Api and the joint deployment (contract row 6).
var database = postgres.AddDatabase("vestalign");

// Aspire 17 obsoletes AddProject<T>; AddDotnetProject takes the path, so the AppHost has no ProjectReference.
var api = builder.AddDotnetProject("api", "../VestAlign.Api/VestAlign.Api.csproj")
    .WithReference(database)
    .WaitFor(database);

// Entra External ID (ADR-0006): only when the AppHost secret store sets Entra:TenantId. Blank (dev-session.ps1 -DevAuth
// sets a space) means the Api runs its development token issuer instead.
if (!string.IsNullOrWhiteSpace(builder.Configuration[EntraSettings.TenantIdKey]))
{
    AddEntraAuthentication(builder, api);
}

// The Angular dev server; proxy.conf.js forwards /api, /health and /alive to the Api (no CORS).
builder.AddJavaScriptApp("web", "../../frontend/vestalign-web", runScriptName: "start")
    .WithPnpm(installArgs: ["--frozen-lockfile"])
    // Fixed port: http://localhost:4200 is the SPA redirect URI registered in Entra (ADR-0006).
    .WithHttpEndpoint(port: 4200, env: "PORT")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();

// The Api validates Entra access tokens: authority on ciamlogin.com, audience = the API app's client id (FinGuard D-370).
// The values are identifiers, not secrets: the AppHost secret store locally, never the repo.
static void AddEntraAuthentication(IDistributedApplicationBuilder builder, IResourceBuilder<Aspire.Hosting.Dotnet.DotnetProjectResource> api)
{
    // Pasted values can carry a trailing CR+LF, which once reached Entra inside the scope (FinGuard, AADSTS500011).
    foreach (var key in new[] { EntraSettings.TenantIdKey, EntraSettings.TenantSubdomainKey, EntraSettings.ApiClientIdKey })
    {
        if (builder.Configuration[key] is { } value)
        {
            builder.Configuration[key] = value.Trim();
        }
    }

    var tenantId = builder.AddParameterFromConfiguration("entra-tenant-id", EntraSettings.TenantIdKey);
    var subdomain = builder.AddParameterFromConfiguration("entra-tenant-subdomain", EntraSettings.TenantSubdomainKey);
    var apiClientId = builder.AddParameterFromConfiguration("entra-api-client-id", EntraSettings.ApiClientIdKey);
    api.WithEnvironment("Authentication__Schemes__Bearer__Authority",
            ReferenceExpression.Create($"https://{subdomain}.ciamlogin.com/{tenantId}/v2.0"))
        .WithEnvironment("Authentication__Schemes__Bearer__Audience", apiClientId);
}

// Configuration keys of the Entra identifiers (AppHost secret store; environment variables Entra__TenantId and so on).
internal static class EntraSettings
{
    public const string TenantIdKey = "Entra:TenantId";
    public const string TenantSubdomainKey = "Entra:TenantSubdomain";
    public const string ApiClientIdKey = "Entra:ApiClientId";
}
