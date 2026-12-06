using Microsoft.Extensions.Time.Testing;
using VestAlign.Application.Features.Catalog.ImportCatalog;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.UnitTests.Features.Catalog;

public sealed class CatalogImporterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeInstrumentRepository _instruments = new();
    private readonly FakeCatalogSnapshotRepository _snapshots = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeCatalogCache _cache = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private CatalogImporter Importer => new(_instruments, _snapshots, _unitOfWork, _cache, new FakeTimeProvider(Now));

    [Fact]
    public async Task Import_EmptyCatalog_AddsEveryInstrumentActiveAndRecordsSnapshot()
    {
        var result = await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX"), Manifests.Entry("VWELX")), _ct);

        Assert.Equal(new CatalogImportResult(Manifests.First, true, 2, 0, 0), result.Value);
        Assert.All(_instruments.Stored, i => Assert.True(i.IsActive));
        var snapshot = Assert.Single(_snapshots.Stored);
        Assert.Equal((Manifests.First, "test source", Now, 2, 0, 0),
            (snapshot.SnapshotDate, snapshot.Source, snapshot.ImportedAt, snapshot.Added, snapshot.Updated, snapshot.Deactivated));
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Import_SameSnapshotDate_ChangesNothing()
    {
        await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX")), _ct);

        var result = await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX", expenseRatio: 0.05m)), _ct);

        Assert.Equal(new CatalogImportResult(Manifests.First, false, 0, 0, 0), result.Value);
        Assert.Single(_snapshots.Stored);
        Assert.Equal(0.07m, _instruments.Get("VBIAX").Attributes.ExpenseRatioPercent);
        Assert.Equal((1, 1), (_unitOfWork.Saves, _cache.Invalidations));
    }

    [Fact]
    public async Task Import_OlderSnapshotDate_ChangesNothing()
    {
        await Importer.ImportAsync(Manifests.Of(Manifests.Next, Manifests.Entry("VBIAX")), _ct);

        var result = await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VWELX")), _ct);

        Assert.False(result.Value.Imported);
        Assert.Single(_instruments.Stored);
    }

    [Fact]
    public async Task Import_NewerSnapshot_AddsUpdatesAndDeactivates()
    {
        await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX"), Manifests.Entry("VWELX"), Manifests.Entry("VWINX")), _ct);

        var result = await Importer.ImportAsync(
            Manifests.Of(Manifests.Next, Manifests.Entry("VBIAX", expenseRatio: 0.05m), Manifests.Entry("VWINX"), Manifests.Entry("VTI")), _ct);

        Assert.Equal(new CatalogImportResult(Manifests.Next, true, 1, 1, 1), result.Value);
        Assert.Equal(0.05m, _instruments.Get("VBIAX").Attributes.ExpenseRatioPercent);
        Assert.False(_instruments.Get("VWELX").IsActive);
        Assert.Equal(Manifests.First, _instruments.Get("VWELX").LastSnapshotDate);
        Assert.Equal(Manifests.Next, _instruments.Get("VWINX").LastSnapshotDate);
        Assert.True(_instruments.Get("VTI").IsActive);
        Assert.Equal(2, _snapshots.Stored.Count);
    }

    [Fact]
    public async Task Import_NewerSnapshot_KeepsAnAdminDeactivatedInstrumentInactive()
    {
        await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX")), _ct);
        _instruments.Get("VBIAX").Deactivate();

        var result = await Importer.ImportAsync(Manifests.Of(Manifests.Next, Manifests.Entry("VBIAX", expenseRatio: 0.05m)), _ct);

        Assert.False(_instruments.Get("VBIAX").IsActive);
        Assert.Equal((1, 0), (result.Value.Updated, result.Value.Deactivated));
    }

    [Fact]
    public async Task Import_MissingInstrumentAlreadyInactive_IsNotCountedAgain()
    {
        await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX"), Manifests.Entry("VWELX")), _ct);
        _instruments.Get("VWELX").Deactivate();

        var result = await Importer.ImportAsync(Manifests.Of(Manifests.Next, Manifests.Entry("VBIAX")), _ct);

        Assert.Equal(0, result.Value.Deactivated);
    }

    [Fact]
    public async Task Import_Imported_InvalidatesCacheAfterSaving()
    {
        await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX")), _ct);

        Assert.Equal((1, 1), (_unitOfWork.Saves, _cache.Invalidations));
    }

    [Theory]
    [InlineData("ticker", "Catalog.TickerInvalid")]
    [InlineData("vehicle", CatalogImporter.ValueNotAllowedCode)]
    [InlineData("assetClass", CatalogImporter.ValueNotAllowedCode)]
    [InlineData("managementStyle", CatalogImporter.ValueNotAllowedCode)]
    [InlineData("horizonClass", CatalogImporter.ValueNotAllowedCode)]
    [InlineData("vanguardFundId", "Catalog.FundIdInvalid")]
    [InlineData("vanguardCategory", InstrumentAttributes.RequiredCode)]
    [InlineData("expenseRatioPercent", "Catalog.ExpenseRatioOutOfRange")]
    [InlineData("vanguardRiskLevel", "Suitability.RiskLevelOutOfRange")]
    [InlineData("minimumInitialInvestmentUsd", InstrumentAttributes.NegativeMinimumCode)]
    [InlineData("equitySharePercent", "Suitability.EquityShareOutOfRange")]
    [InlineData("targetYear", InstrumentAttributes.TargetYearNotAllowedCode)]
    [InlineData("profileUrl", "Catalog.UrlInvalid")]
    [InlineData("summaryProspectusUrl", InstrumentAttributes.UrlHostNotAllowedCode)]
    public async Task Import_OneFieldInvalid_FailsWithThatFieldAndWritesNothing(string field, string code)
    {
        var valid = Manifests.Entry("VBIAX");
        var invalid = field switch
        {
            "ticker" => valid with { Ticker = "vbiax" },
            "vehicle" => valid with { Vehicle = "Etf" },
            "assetClass" => valid with { AssetClass = "Bonds" },
            "managementStyle" => valid with { ManagementStyle = "0" },
            "horizonClass" => valid with { HorizonClass = "moderateAllocation" },
            "vanguardFundId" => valid with { VanguardFundId = "2" },
            "vanguardCategory" => valid with { VanguardCategory = "" },
            "expenseRatioPercent" => valid with { ExpenseRatioPercent = 2m },
            "vanguardRiskLevel" => valid with { VanguardRiskLevel = 6 },
            "minimumInitialInvestmentUsd" => valid with { MinimumInitialInvestmentUsd = -1 },
            "equitySharePercent" => valid with { EquitySharePercent = 120m },
            "targetYear" => valid with { TargetYear = 2030 },
            "profileUrl" => valid with { ProfileUrl = "http://investor.vanguard.com/x" },
            _ => valid with { SummaryProspectusUrl = "https://example.com/sp2.pdf" },
        };

        var result = await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VWELX"), invalid), _ct);

        var error = Assert.Single(Assert.IsType<ValidationError>(result.Error).Errors);
        Assert.Equal(($"instruments[1].{field}", code), (error.Field, error.Code));
        Assert.Empty(_instruments.Stored);
        Assert.Empty(_snapshots.Stored);
        Assert.Equal((0, 0), (_unitOfWork.Saves, _cache.Invalidations));
    }

    [Fact]
    public async Task Import_DuplicateTicker_FailsOnTheSecondEntry()
    {
        var result = await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX"), Manifests.Entry("VBIAX")), _ct);

        var error = Assert.Single(Assert.IsType<ValidationError>(result.Error).Errors);
        Assert.Equal(("instruments[1].ticker", CatalogImporter.DuplicateTickerCode), (error.Field, error.Code));
    }

    [Fact]
    public async Task Import_NoInstruments_FailsWithEmpty()
    {
        var result = await Importer.ImportAsync(Manifests.Of(Manifests.First), _ct);

        Assert.Equal(CatalogImporter.EmptyCode, Assert.Single(Assert.IsType<ValidationError>(result.Error).Errors).Code);
    }

    [Fact]
    public async Task Import_InvalidManifestForImportedDate_StillFails()
    {
        await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX")), _ct);

        var result = await Importer.ImportAsync(Manifests.Of(Manifests.First, Manifests.Entry("VBIAX") with { VanguardRiskLevel = 0 }), _ct);

        Assert.True(result.IsFailure);
    }
}
