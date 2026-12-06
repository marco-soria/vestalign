using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using VestAlign.Application.Features.Catalog;
using VestAlign.Infrastructure.Catalog;

namespace VestAlign.Api.IntegrationTests;

// Brief #11: the newest shipped manifest is imported at startup, after migrations and under the same advisory lock.
public sealed class CatalogImportTests(PostgresFixture postgres)
{
    private const string Instruments = "SELECT count(*) FROM vestalign.instruments";
    private const string ActiveInstruments = "SELECT count(*) FROM vestalign.instruments WHERE is_active";
    private const string Snapshots = "SELECT count(*) FROM vestalign.catalog_snapshots";

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Startup_EmptyDatabase_ImportsTheShippedManifestOnce()
    {
        var connectionString = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using var factory = new VestAlignApiFactory(connectionString);

        _ = factory.Server;

        Assert.Equal(37, await TestDatabase.ScalarAsync(connectionString, ActiveInstruments, _ct));
        Assert.Equal(1, await TestDatabase.ScalarAsync(connectionString, Snapshots, _ct));
        Assert.Equal(37, await TestDatabase.ScalarAsync(connectionString,
            "SELECT added FROM vestalign.catalog_snapshots WHERE snapshot_date = '2026-12-05' AND updated = 0 AND deactivated = 0", _ct));
    }

    [Fact]
    public async Task Startup_Import_LogsCountsAndIsoDateButNoInstrumentData()
    {
        var connectionString = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using var factory = new VestAlignApiFactory(connectionString, configure: builder =>
            builder.ConfigureTestServices(services => services.AddLogging(logging => logging.AddFakeLogging())));

        _ = factory.Server;

        var logs = factory.Services.GetFakeLogCollector().GetSnapshot();
        Assert.Contains(logs, record => record.Message == "Catalog snapshot 2026-12-05 imported: 37 added, 0 updated, 0 deactivated");
        Assert.DoesNotContain(logs, record => record.Message.Contains("VBIAX", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Startup_Restart_ChangesNothing()
    {
        var connectionString = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using (var first = new VestAlignApiFactory(connectionString))
        {
            _ = first.Server;
        }

        var rowVersions = await TestDatabase.ScalarAsync(connectionString, "SELECT sum(xmin::text::bigint) FROM vestalign.instruments", _ct);
        await using var second = new VestAlignApiFactory(connectionString);
        _ = second.Server;

        Assert.Equal(37, await TestDatabase.ScalarAsync(connectionString, Instruments, _ct));
        Assert.Equal(1, await TestDatabase.ScalarAsync(connectionString, Snapshots, _ct));
        // No row was rewritten: xmin changes on every update.
        Assert.Equal(rowVersions, await TestDatabase.ScalarAsync(connectionString, "SELECT sum(xmin::text::bigint) FROM vestalign.instruments", _ct));
    }

    [Fact]
    public async Task Startup_NewerSnapshot_DeactivatesMissingUpdatesChangedAndKeepsAdminDeactivation()
    {
        var connectionString = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using (var first = new VestAlignApiFactory(connectionString))
        {
            _ = first.Server;
        }

        // What an admin deactivation (#13) leaves behind.
        await TestDatabase.ScalarAsync(connectionString, "UPDATE vestalign.instruments SET is_active = false WHERE ticker = 'VTI' RETURNING 1", _ct);
        var shipped = CatalogManifests.Shipped();
        var newer = shipped with
        {
            SnapshotDate = new DateOnly(2027, 3, 1),
            Instruments =
            [
                .. shipped.Instruments
                    .Where(i => i.Ticker != "VB")
                    .Select(i => i.Ticker == "VBIAX" ? i with { ExpenseRatioPercent = 0.05m } : i),
            ],
        };
        await using var second = new VestAlignApiFactory(connectionString, configure: CatalogManifests.Importing(newer));

        _ = second.Server;

        Assert.Equal(0, await TestDatabase.ScalarAsync(connectionString, "SELECT count(*) FROM vestalign.instruments WHERE ticker IN ('VB', 'VTI') AND is_active", _ct));
        Assert.Equal(5, await TestDatabase.ScalarAsync(connectionString, "SELECT expense_ratio_percent * 100 FROM vestalign.instruments WHERE ticker = 'VBIAX'", _ct));
        Assert.Equal(37, await TestDatabase.ScalarAsync(connectionString, Instruments, _ct));
        Assert.Equal(1, await TestDatabase.ScalarAsync(connectionString,
            "SELECT count(*) FROM vestalign.catalog_snapshots WHERE snapshot_date = '2027-03-01' AND added = 0 AND updated = 1 AND deactivated = 1", _ct));
    }

    [Fact]
    public async Task Startup_InvalidManifest_FailsTheStartAndNamesTheField()
    {
        var connectionString = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        var shipped = CatalogManifests.Shipped();
        var broken = shipped with { Instruments = [shipped.Instruments[0] with { VanguardRiskLevel = 0 }] };
        await using var factory = new VestAlignApiFactory(connectionString, configure: CatalogManifests.Importing(broken));

        var error = Assert.Throws<InvalidOperationException>(() => factory.Server);

        Assert.Contains("instruments[0].vanguardRiskLevel: Suitability.RiskLevelOutOfRange", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, await TestDatabase.ScalarAsync(connectionString, Snapshots, _ct));
    }

    [Fact]
    public async Task CatalogCache_AfterImport_HoldsEveryActiveInstrument()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();

        var active = await scope.ServiceProvider.GetRequiredService<ICatalogCache>().GetActiveAsync(_ct);

        Assert.Equal(37, active.Count);
    }

    [Fact]
    public void ManifestReader_ShippedFile_Reads37Instruments()
    {
        var manifest = CatalogManifests.Shipped();

        Assert.Equal((CatalogManifests.ShippedDate, 37), (manifest.SnapshotDate, manifest.Instruments.Count));
    }

    [Theory]
    [InlineData("""{"snapshotDate":"2026-12-05","source":"s","instruments":[],"extra":1}""")]
    [InlineData("""{"snapshotDate":"2026-12-05","source":"s"}""")]
    [InlineData("""{"snapshotDate":"2026-12-05","source":null,"instruments":[]}""")]
    [InlineData("""{"SnapshotDate":"2026-12-05","source":"s","instruments":[]}""")]
    public void ManifestReader_NotStrictlyShaped_Throws(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));

        Assert.Throws<JsonException>(() => CatalogManifestReader.Read(stream));
    }
}
