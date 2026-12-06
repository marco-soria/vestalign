using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VestAlign.Application.Features.Catalog.ImportCatalog;
using VestAlign.Domain.Common;
using VestAlign.Infrastructure.Catalog;

namespace VestAlign.Infrastructure.Persistence;

/// <summary>
/// Applies pending migrations before the Api serves requests (contract row 5). Every instance takes the same
/// PostgreSQL advisory lock first, so only one migrates at a time and the others then find nothing to do. Lock,
/// migration and unlock run on one connection the migrator opens itself: the context keeps a connection it did not
/// open, and an advisory lock belongs to the session that took it. Inside the same lock it then imports the newest
/// shipped catalog manifest when it is newer than the last import (Brief #11); an invalid manifest fails the start.
/// </summary>
public sealed partial class DatabaseMigrator(IServiceScopeFactory scopes, ILogger<DatabaseMigrator> logger) : IHostedService
{
    /// <summary>"VESTALIG" in ASCII (0x56 0x45 0x53 0x54 0x41 0x4C 0x49 0x47); never FinGuard's key.</summary>
    public const long AdvisoryLockKey = 0x5645_5354_414C_4947;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var manifest = scope.ServiceProvider.GetRequiredService<ICatalogManifestSource>().Load();
        var database = scope.ServiceProvider.GetRequiredService<VestAlignDbContext>().Database;
        await database.OpenConnectionAsync(cancellationToken);
        try
        {
            await database.ExecuteSqlAsync($"SELECT pg_advisory_lock({AdvisoryLockKey})", cancellationToken);
            try
            {
                var pending = (await database.GetPendingMigrationsAsync(cancellationToken)).Count();
                await database.MigrateAsync(cancellationToken);
                LogMigrated(logger, pending);
                await ImportCatalogAsync(scope.ServiceProvider.GetRequiredService<CatalogImporter>(), manifest, cancellationToken);
            }
            finally
            {
                // Not cancellable: the lock must go back even when startup is aborted. Closing the session frees it too.
                await database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({AdvisoryLockKey})", CancellationToken.None);
            }
        }
        finally
        {
            await database.CloseConnectionAsync();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task ImportCatalogAsync(CatalogImporter importer, CatalogManifest manifest, CancellationToken cancellationToken)
    {
        var result = await importer.ImportAsync(manifest, cancellationToken);
        if (result.IsFailure)
        {
            // The manifest ships with the code: a failure is a bug, so the start fails. Field names and codes only.
            var detail = result.Error is ValidationError validation
                ? string.Join("; ", validation.Errors.Select(e => $"{e.Field}: {e.Code}"))
                : result.Error.Code;
            throw new InvalidOperationException($"The catalog manifest is invalid: {detail}");
        }

        var import = result.Value;
        if (import.Imported)
        {
            LogCatalogImported(logger, import.SnapshotDate, import.Added, import.Updated, import.Deactivated);
        }
        else
        {
            LogCatalogCurrent(logger, import.SnapshotDate);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrated: {PendingMigrations} pending migration(s) applied")]
    private static partial void LogMigrated(ILogger logger, int pendingMigrations);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Catalog snapshot {SnapshotDate:yyyy-MM-dd} imported: {Added} added, {Updated} updated, {Deactivated} deactivated")]
    private static partial void LogCatalogImported(ILogger logger, DateOnly snapshotDate, int added, int updated, int deactivated);

    [LoggerMessage(Level = LogLevel.Information, Message = "Catalog is current at snapshot {SnapshotDate:yyyy-MM-dd}")]
    private static partial void LogCatalogCurrent(ILogger logger, DateOnly snapshotDate);
}
