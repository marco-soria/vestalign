using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Api.IntegrationTests;

// Contract row 5: migrations at startup under a PostgreSQL advisory lock, idempotent.
public sealed class StartupMigrationTests(PostgresFixture postgres)
{
    private const string HistoryCount = "SELECT count(*) FROM vestalign.__ef_migrations_history";
    private const string DistinctHistoryCount = "SELECT count(DISTINCT migration_id) FROM vestalign.__ef_migrations_history";

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Startup_EmptyDatabase_AppliesEveryMigrationIntoVestalignSchema()
    {
        var connectionString = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using var factory = new VestAlignApiFactory(connectionString);

        _ = factory.Server;

        Assert.Equal(Migrations(factory).Count, await TestDatabase.ScalarAsync(connectionString, HistoryCount, _ct));
        Assert.EndsWith("_Initial", Migrations(factory)[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Startup_Restart_AppliesNothing()
    {
        var connectionString = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using (var first = new VestAlignApiFactory(connectionString))
        {
            _ = first.Server;
        }

        await using var second = new VestAlignApiFactory(connectionString);
        _ = second.Server;

        await using var scope = second.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<VestAlignDbContext>().Database;
        Assert.Empty(await database.GetPendingMigrationsAsync(_ct));
        Assert.Equal(Migrations(second).Count, await TestDatabase.ScalarAsync(connectionString, HistoryCount, _ct));
    }

    [Fact]
    public async Task Startup_TwoInstancesConcurrently_BothWaitOnTheLockAndApplyEachMigrationAndImportOnce()
    {
        var connectionString = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using var first = new VestAlignApiFactory(connectionString);
        await using var second = new VestAlignApiFactory(connectionString);

        // The test holds the lock, so both hosts must be inside their startup at the same time, blocked on it.
        await using var holder = new NpgsqlConnection(connectionString);
        await holder.OpenAsync(_ct);
        await ExecuteAsync(holder, $"SELECT pg_advisory_lock({DatabaseMigrator.AdvisoryLockKey})");
        var starting = Task.WhenAll(Task.Run(() => first.Server, _ct), Task.Run(() => second.Server, _ct));
        await WaitUntilAsync(async () => await Locks(connectionString, granted: false) == 2, starting);
        await ExecuteAsync(holder, $"SELECT pg_advisory_unlock({DatabaseMigrator.AdvisoryLockKey})");

        await starting;

        var expected = Migrations(first).Count;
        Assert.Equal(expected, await TestDatabase.ScalarAsync(connectionString, HistoryCount, _ct));
        Assert.Equal(expected, await TestDatabase.ScalarAsync(connectionString, DistinctHistoryCount, _ct));
        // The catalog import runs inside the same lock: one snapshot, every instrument once (Brief #11).
        Assert.Equal(1, await TestDatabase.ScalarAsync(connectionString, "SELECT count(*) FROM vestalign.catalog_snapshots", _ct));
        Assert.Equal(37, await TestDatabase.ScalarAsync(connectionString, "SELECT count(*) FROM vestalign.instruments", _ct));
        // Unlock ran on the session that took the lock: nothing is left held.
        Assert.Equal(0, await Locks(connectionString, granted: true));
    }

    private static IReadOnlyList<string> Migrations(VestAlignApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        return [.. scope.ServiceProvider.GetRequiredService<VestAlignDbContext>().Database.GetMigrations()];
    }

    // pg_locks is cluster-wide: other tests migrate their own databases in the same container concurrently.
    private Task<long> Locks(string connectionString, bool granted) =>
        TestDatabase.ScalarAsync(connectionString,
            $"SELECT count(*) FROM pg_locks WHERE locktype = 'advisory' AND granted = {(granted ? "true" : "false")} " +
            "AND database = (SELECT oid FROM pg_database WHERE datname = current_database()) " +
            $"AND ((classid::bigint << 32) | objid::bigint) = {DatabaseMigrator.AdvisoryLockKey}",
            _ct);

    private async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(_ct);
    }

    private async Task WaitUntilAsync(Func<Task<bool>> condition, Task starting)
    {
        var deadline = TimeSpan.FromSeconds(60);
        var waited = TimeSpan.Zero;
        while (!await condition())
        {
            // A host that failed to start would never wait on the lock; surface its exception instead of timing out.
            if (starting.IsFaulted)
            {
                await starting;
            }

            Assert.True(waited < deadline, "Both hosts did not reach the advisory lock within 60 s.");
            await Task.Delay(100, _ct);
            waited += TimeSpan.FromMilliseconds(100);
        }
    }
}
