using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Connection string name shared with the AppHost and the joint deployment (contract row 6).</summary>
    public const string ConnectionName = "vestalign";

    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        // The Aspire client integration adds the database health check (part of /health) and telemetry.
        builder.AddNpgsqlDbContext<VestAlignDbContext>(
            ConnectionName,
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());
        return builder;
    }
}
