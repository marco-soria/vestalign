using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Application.Features.Assessments;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Embeddings;
using VestAlign.Application.Features.Exploration;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Application.Features.Users;
using VestAlign.Infrastructure.Assessments;
using VestAlign.Infrastructure.Authentication;
using VestAlign.Infrastructure.Catalog;
using VestAlign.Infrastructure.Embeddings;
using VestAlign.Infrastructure.Narrative;
using VestAlign.Infrastructure.Persistence;
using VestAlign.Infrastructure.Prospectuses;
using VestAlign.Infrastructure.Recommendations;
using VestAlign.Infrastructure.Users;

namespace VestAlign.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Connection string name shared with the AppHost and the joint deployment (contract row 6).</summary>
    public const string ConnectionName = "vestalign";

    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        var configured = builder.Configuration.GetConnectionString(ConnectionName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionName}' is missing.");
        // No Kerberos anywhere (local or shared PostgreSQL). Npgsql's default GSS encryption probe loads libgssapi_krb5,
        // which the chiseled image lacks, and the runtime then prints two plain-text lines to stderr (contract row 8
        // wants JSON lines only).
        var connectionString = new NpgsqlConnectionStringBuilder(configured) { GssEncryptionMode = GssEncryptionMode.Disable }
            .ConnectionString;

        // Not pooled: the context takes the scoped domain event dispatcher. Enrich adds what AddNpgsqlDbContext would:
        // the database health check (part of /health), retries and telemetry.
        builder.Services.AddDbContext<VestAlignDbContext>(options => ConfigureDbContext(options, connectionString));
        builder.EnrichNpgsqlDbContext<VestAlignDbContext>();
        builder.Services.AddScoped<IUnitOfWork>(services => services.GetRequiredService<VestAlignDbContext>());
        builder.Services.AddHostedService<DatabaseMigrator>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<IUserReadService, UserReadService>();
        builder.Services.AddScoped<IAssessmentRepository, AssessmentRepository>();
        builder.Services.AddScoped<IAssessmentReadService, AssessmentReadService>();
        builder.Services.AddHybridCache();
        builder.Services.AddSingleton<ICatalogManifestSource, EmbeddedCatalogManifestSource>();
        builder.Services.AddScoped<IInstrumentRepository, InstrumentRepository>();
        builder.Services.AddScoped<ICatalogSnapshotRepository, CatalogSnapshotRepository>();
        builder.Services.AddScoped<ICatalogReadService, CatalogReadService>();
        builder.Services.AddScoped<ICatalogCache, HybridCatalogCache>();
        builder.Services.AddScoped<IProspectusRepository, ProspectusRepository>();
        builder.Services.AddScoped<IProspectusReadService, ProspectusReadService>();
        builder.Services.AddScoped<IRecommendationRepository, RecommendationRepository>();
        builder.Services.AddScoped<IRecommendationReadService, RecommendationReadService>();
        // The precomputed context paragraphs (ADR-0010): loaded once, never a model at runtime.
        builder.Services.AddSingleton(services => EmbeddedContextCatalog.Load(services.GetRequiredService<ICatalogManifestSource>()));
        builder.Services.AddHostedService<ContextCatalogStartupLog>();
        builder.Services.AddSingleton<IPdfTextExtractor, PdfPigTextExtractor>();
        builder.Services.AddSingleton<IEmbeddingSeedSource, EmbeddedEmbeddingSeedSource>();
        builder.Services.AddScoped<IEmbeddingSeedRepository, EmbeddingSeedRepository>();
        builder.Services.AddScoped<IUsableChunkCache, HybridUsableChunkCache>();
        builder.Services.AddScoped<IExplorationQueries, ExplorationQueries>();
        // The only outbound client of the app (ADR-0007); the service defaults add the standard resilience handler.
        builder.Services.AddHttpClient<IProspectusFetcher, VanguardProspectusFetcher>()
            .ConfigurePrimaryHttpMessageHandler(VanguardProspectusFetcher.CreatePrimaryHandler);
        return builder;
    }

    /// <summary>Shared by the Api and the design-time factory, so migrations see the same model and history table.</summary>
    internal static void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql
                .MigrationsHistoryTable(VestAlignDbContext.MigrationsHistoryTable, VestAlignDbContext.Schema)
                // pgvector's type mapping and its type on the data source EF Core builds (ADR-0009).
                .UseVector())
            .UseSnakeCaseNamingConvention();
}
