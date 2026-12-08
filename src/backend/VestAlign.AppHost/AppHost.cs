using Microsoft.Extensions.Configuration;
using VestAlign.Shared;

var builder = DistributedApplication.CreateBuilder(args);

// Connection string name shared with the Api and the joint deployment (contract row 6).
const string ConnectionName = "vestalign";

// Deploy:Target (ADR-0008): local (default, `aspire run` and the AppHost tests) or compose (`aspire publish` through
// scripts/compose-publish.ps1). Any other value stops the AppHost.
var target = DeploySettings.ReadTarget(builder);

// Aspire 17 obsoletes AddProject<T>; AddDotnetProject takes the path, so the AppHost has no ProjectReference.
var api = builder.AddDotnetProject("api", "../VestAlign.Api/VestAlign.Api.csproj");

if (target == DeployTarget.Compose)
{
    // The database lives on the shared PostgreSQL server (contract row 6): no PostgreSQL service in the Compose file.
    api.WithReference(builder.AddConnectionString(ConnectionName));
    AddComposeHosting(builder, api, AddEntraAuthentication(builder, api));
}
else
{
    AddLocalResources(builder, api);
}

builder.Build().Run();

// Today's local model: PostgreSQL in a container, the Api, the Angular dev server.
static void AddLocalResources(IDistributedApplicationBuilder builder, IResourceBuilder<Aspire.Hosting.Dotnet.DotnetProjectResource> api)
{
    // PostgreSQL 18 with pgvector (VA-R-005), pinned by digest in src/backend/Shared/PostgresImage.cs, the one place the
    // integration tests read it from too.
    var postgres = builder.AddPostgres("postgres")
        .WithImage(PostgresImage.Image, PostgresImage.Tag)
        .WithImageSHA256(PostgresImage.Sha256)
        .WithDataVolume("vestalign-postgres-data");

    // Connection name shared with the Api and the joint deployment (contract row 6).
    var database = postgres.AddDatabase(ConnectionName);
    api.WithReference(database).WaitFor(database);

    // Entra External ID (ADR-0006): only when the AppHost secret store sets Entra:TenantId. Blank (dev-session.ps1
    // -DevAuth sets a space) means the Api runs its development token issuer instead.
    if (!string.IsNullOrWhiteSpace(builder.Configuration[EntraSettings.TenantIdKey]))
    {
        AddEntraAuthentication(builder, api);
    }

    if (builder.Configuration.GetValue(AiSettings.EnabledKey, defaultValue: false))
    {
        AddAiTools(builder, database);
    }

    // The Angular dev server; proxy.conf.js forwards /api, /health and /alive to the Api (no CORS).
    builder.AddJavaScriptApp("web", "../../frontend/vestalign-web", runScriptName: "start")
        .WithPnpm(installArgs: ["--frozen-lockfile"])
        // Fixed port: http://localhost:4200 is the SPA redirect URI registered in Entra (ADR-0006).
        .WithHttpEndpoint(port: 4200, env: "PORT")
        .WithReference(api)
        .WaitFor(api);
}

// Offline AI tools: a local Ollama with two pinned models and two development tools. The embedding tool writes
// samples/embeddings/ (ADR-0009, Brief #17); the context catalog tool writes the draft context catalog the owner reviews
// (ADR-0010, Brief #20). Opt in with VestAlign:Ai:Enabled=true (`dev-session.ps1 -StartAspire -WithAi`). The Api never
// references a model: it only imports the committed seed and embeds the reviewed catalog.
static void AddAiTools(IDistributedApplicationBuilder builder, IResourceBuilder<PostgresDatabaseResource> database)
{
    // The data volume keeps the downloaded models (about 274 MB and 2.5 GB) across sessions; never remove it to "clean up".
    var ollama = builder.AddOllama("ollama")
        .WithDataVolume("vestalign-ollama-data")
        // Unload the model after two idle minutes instead of Ollama's default five (as FinGuard).
        .WithEnvironment("OLLAMA_KEEP_ALIVE", "2m");
    // The tag the tool pins by digest (tools/VestAlign.EmbeddingTool/NomicEmbedder.cs).
    var model = ollama.AddModel(AiSettings.ModelConnectionName, AiSettings.ModelName);

    builder.AddDotnetProject("embedding-tool", "../../../tools/VestAlign.EmbeddingTool/VestAlign.EmbeddingTool.csproj")
        .WithReference(database)
        .WithReference(model)
        .WaitFor(database)
        .WaitFor(model)
        .WithEnvironment("EmbeddingTool__OutputDirectory",
            Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "../../../samples/embeddings")))
        // Runs only when started from the dashboard: it calls the model for every chunk of every prospectus.
        .WithExplicitStart();

    // The tag the tool pins by digest (tools/VestAlign.ContextCatalogTool/Program.cs). No database: the input is enums.
    var contextModel = ollama.AddModel(AiSettings.ContextModelConnectionName, AiSettings.ContextModelName);
    builder.AddDotnetProject("context-catalog-tool", "../../../tools/VestAlign.ContextCatalogTool/VestAlign.ContextCatalogTool.csproj")
        .WithReference(contextModel)
        .WaitFor(contextModel)
        .WithEnvironment("ContextCatalogTool__OutputPath",
            Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "../VestAlign.Infrastructure/Narrative/context-catalog.json")))
        // Runs only when started from the dashboard: it writes a new draft the owner must review.
        .WithExplicitStart();
}

// The Api validates Entra access tokens: authority on ciamlogin.com, audience = the API app's client id (FinGuard D-370).
// The values are identifiers, not secrets: the AppHost secret store locally, environment variables in Compose.
static EntraParameters AddEntraAuthentication(IDistributedApplicationBuilder builder, IResourceBuilder<Aspire.Hosting.Dotnet.DotnetProjectResource> api)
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
    return new EntraParameters(tenantId, subdomain, apiClientId);
}

// Publish target compose (ADR-0008): the Api and the web entry container on one private network, no database service,
// no dashboard, no host port. The shared proxy on the VPS reaches web on the Docker network (contract row 2);
// deploy/compose/compose.local.yml maps a host port for local runs only.
static void AddComposeHosting(IDistributedApplicationBuilder builder, IResourceBuilder<Aspire.Hosting.Dotnet.DotnetProjectResource> api, EntraParameters entra)
{
    builder.AddDockerComposeEnvironment("compose")
        // Telemetry goes to OTEL_EXPORTER_OTLP_ENDPOINT when the host sets one; the dashboard is another public surface.
        .WithDashboard(false)
        // A fixed subnet, so the Api can trust forwarded headers from this network only (ForwardedHeaders:KnownNetworks).
        .ConfigureComposeFile(file =>
        {
            foreach (var network in file.Networks.Values)
            {
                network.Ipam = new Aspire.Hosting.Docker.Resources.ServiceNodes.Ipam
                {
                    Config = [new Dictionary<string, string> { ["subnet"] = ComposeSettings.Subnet }],
                };
            }
        });

    api.WithEnvironment("ASPNETCORE_ENVIRONMENT", "Production")
        .WithEnvironment("ForwardedHeaders__KnownNetworks", ComposeSettings.Subnet)
        .PublishAsDockerComposeService((_, service) =>
        {
            // Inside the network only: no host port. 8080 is the .NET container default.
            service.Environment["HTTP_PORTS"] = ComposeSettings.Port;
            // A readable variable name instead of the parameter's default (VESTALIGN), as FinGuard D-462.
            service.Environment[$"ConnectionStrings__{ConnectionName}"] = "${VESTALIGN_DB_CONNECTION_STRING}";
            service.Expose = [ComposeSettings.Port];
            service.Ports = [];
            service.Restart = "unless-stopped";
        });

    var webClientId = builder.AddParameter("entra-web-client-id");
    var redirectUri = builder.AddParameter("entra-redirect-uri");
    builder.AddDockerfile("web", "../../frontend/vestalign-web")
        .WithHttpEndpoint(targetPort: 8080)
        .WithEnvironment("AUTH_MODE", "entra")
        .WithEnvironment("ENTRA_CLIENT_ID", webClientId)
        .WithEnvironment("ENTRA_AUTHORITY", ReferenceExpression.Create($"https://{entra.Subdomain}.ciamlogin.com/{entra.TenantId}"))
        .WithEnvironment("ENTRA_API_SCOPE", ReferenceExpression.Create($"api://{entra.ApiClientId}/access_as_user"))
        .WithEnvironment("ENTRA_REDIRECT_URI", redirectUri)
        .WaitFor(api)
        .PublishAsDockerComposeService((_, service) =>
        {
            // The shared proxy's address range on the VPS; empty trusts no proxy, so X-Forwarded-* is ignored.
            service.Environment["TRUSTED_PROXY_CIDR"] = "${TRUSTED_PROXY_CIDR:-}";
            service.Expose = [ComposeSettings.Port];
            service.Ports = [];
            service.Restart = "unless-stopped";
        });
}

// Configuration keys of the Entra identifiers (AppHost secret store; environment variables Entra__TenantId and so on).
internal static class EntraSettings
{
    public const string TenantIdKey = "Entra:TenantId";
    public const string TenantSubdomainKey = "Entra:TenantSubdomain";
    public const string ApiClientIdKey = "Entra:ApiClientId";
}

// The development AI tools (environment variable VestAlign__Ai__Enabled, set by dev-session.ps1 -WithAi).
internal static class AiSettings
{
    public const string EnabledKey = "VestAlign:Ai:Enabled";
    public const string ModelConnectionName = "embeddings";
    public const string ModelName = "nomic-embed-text:v1.5";
    public const string ContextModelConnectionName = "context-model";
    public const string ContextModelName = "phi4-mini:3.8b";
}

internal sealed record EntraParameters(
    IResourceBuilder<ParameterResource> TenantId,
    IResourceBuilder<ParameterResource> Subdomain,
    IResourceBuilder<ParameterResource> ApiClientId);

internal enum DeployTarget
{
    Local,
    Compose,
}

// Configuration key of the deployment target (environment variable Deploy__Target).
internal static class DeploySettings
{
    public const string TargetKey = "Deploy:Target";

    /// <summary>
    /// <c>local</c> when unset, or <c>compose</c>; trimmed and case-insensitive. Any other value fails, and so does
    /// compose outside publish mode (it describes the deployment, it is not a way to run the app).
    /// </summary>
    public static DeployTarget ReadTarget(IDistributedApplicationBuilder builder)
    {
        var target = builder.Configuration[TargetKey]?.Trim().ToLowerInvariant() switch
        {
            null or "" or "local" => DeployTarget.Local,
            "compose" => DeployTarget.Compose,
            _ => throw new InvalidOperationException(
                $"{TargetKey} must be 'local' or 'compose' (environment variable Deploy__Target)."),
        };

        return target == DeployTarget.Compose && !builder.ExecutionContext.IsPublishMode
            ? throw new InvalidOperationException($"{TargetKey}=compose is a publish target: run scripts/compose-publish.ps1.")
            : target;
    }
}

// The Compose output (ADR-0008).
internal static class ComposeSettings
{
    // Outside Docker's default address pools and FinGuard's 10.89.0.0/24 (contract row 7).
    public const string Subnet = "10.90.0.0/24";
    public const string Port = "8080";
}
