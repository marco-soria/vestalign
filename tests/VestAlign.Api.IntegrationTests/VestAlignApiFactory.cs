using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Api.IntegrationTests;

/// <summary>
/// The Api as tests boot it, against the given database and with the API docs switched on or off (null: as the
/// environment's own configuration says).
/// <paramref name="configure"/> runs last, so a test can override any setting or service.
/// </summary>
public sealed class VestAlignApiFactory(
    string connectionString, bool? docsEnabled = false, Action<IWebHostBuilder>? configure = null)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:vestalign", connectionString);
        // Explicit, because appsettings.Development.json switches the docs on.
        if (docsEnabled is { } enabled)
        {
            builder.UseSetting("Api:Docs:Enabled", enabled ? "true" : "false");
        }

        configure?.Invoke(builder);
    }

    /// <summary>For hosts that must start without a reachable database: the startup migration is taken out.</summary>
    public static void WithoutStartupMigration(IWebHostBuilder builder) =>
        builder.ConfigureServices(services => services.Remove(
            services.Single(descriptor => descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(DatabaseMigrator))));
}
