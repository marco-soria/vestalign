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

// The Angular dev server; proxy.conf.js forwards /api, /health and /alive to the Api (no CORS).
builder.AddJavaScriptApp("web", "../../frontend/vestalign-web", runScriptName: "start")
    .WithPnpm(installArgs: ["--frozen-lockfile"])
    // Fixed port: http://localhost:4200 is the SPA redirect URI registered in Entra (ADR-0006).
    .WithHttpEndpoint(port: 4200, env: "PORT")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
