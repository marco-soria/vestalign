var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL 18 with pgvector (VA-R-005). Pinned by the multi-arch index digest of pgvector/pgvector:pg18-trixie
// (resolved 2026-12-05, pgvector 0.8.7, PostgreSQL 18.7). Refresh the digest deliberately, never by tag drift.
var postgres = builder.AddPostgres("postgres")
    .WithImage("pgvector/pgvector", "pg18-trixie")
    .WithImageSHA256("ab49524d18df7200b74ac9a475e1db6297fc1eb57da4c214c63d10ecc4b754fa")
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
