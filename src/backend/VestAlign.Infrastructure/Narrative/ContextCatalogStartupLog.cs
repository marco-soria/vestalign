using System.Globalization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VestAlign.Application.Features.Recommendations.Narrative;

namespace VestAlign.Infrastructure.Narrative;

/// <summary>
/// Loads the context catalog at startup and logs its counts, never its text (ADR-0010). compose-smoke checks the line,
/// because the smoke cannot sign in to read a recommendation.
/// </summary>
internal sealed partial class ContextCatalogStartupLog(ContextCatalog catalog, ILogger<ContextCatalogStartupLog> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var reviewedOn = catalog.File?.ReviewedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "never";
        LogLoaded(logger, catalog.File?.Version ?? 0, catalog.Count, catalog.Dropped, reviewedOn);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Context catalog: version {CatalogVersion}, {Entries} entries, {Dropped} dropped, reviewed {ReviewedOn}")]
    private static partial void LogLoaded(ILogger logger, int catalogVersion, int entries, int dropped, string reviewedOn);
}
