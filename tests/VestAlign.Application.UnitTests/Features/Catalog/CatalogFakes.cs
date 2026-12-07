using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Application.Common.Paging;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Catalog.ImportCatalog;
using VestAlign.Domain.Catalog;

namespace VestAlign.Application.UnitTests.Features.Catalog;

internal sealed class FakeInstrumentRepository : IInstrumentRepository
{
    public List<Instrument> Stored { get; } = [];

    public Task<IReadOnlyList<Instrument>> ListAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Instrument>>([.. Stored]);

    public Task<Instrument?> GetByTickerAsync(Ticker ticker, CancellationToken cancellationToken) =>
        Task.FromResult(Stored.SingleOrDefault(i => i.Ticker == ticker));

    public void Add(Instrument instrument) => Stored.Add(instrument);

    public Instrument Get(string ticker) => Stored.Single(i => i.Ticker.Value == ticker);

    /// <summary>The version every instrument reports; a test bumps it to model a save.</summary>
    public int Version { get; set; } = 1;

    public string GetVersion(Instrument instrument) => Version.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

internal sealed class FakeCatalogSnapshotRepository : ICatalogSnapshotRepository
{
    public List<CatalogSnapshot> Stored { get; } = [];

    public Task<CatalogSnapshot?> GetLatestAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Stored.MaxBy(s => s.SnapshotDate));

    public void Add(CatalogSnapshot snapshot) => Stored.Add(snapshot);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int Saves { get; private set; }

    /// <summary>Runs on each save; throw a <see cref="ConcurrencyConflictException"/> here to simulate a lost race.</summary>
    public Action? OnSave { get; set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        OnSave?.Invoke();
        Saves++;
        return Task.FromResult(0);
    }
}

internal sealed class FakeCatalogCache : ICatalogCache
{
    public int Invalidations { get; private set; }

    public List<InstrumentDetail> Active { get; } = [];

    public ValueTask<IReadOnlyList<InstrumentDetail>> GetActiveAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<InstrumentDetail>>([.. Active]);

    public ValueTask InvalidateAsync(CancellationToken cancellationToken)
    {
        Invalidations++;
        return ValueTask.CompletedTask;
    }
}

/// <summary>Serves one instrument (VBIAX) and records the list call it got.</summary>
internal sealed class FakeCatalogReadService(DateOnly? snapshotDate) : ICatalogReadService
{
    public (InstrumentFilter Filter, PagedRequest Paging, SortOrder Sort)? LastList { get; private set; }

    public Task<DateOnly?> GetLatestSnapshotDateAsync(CancellationToken cancellationToken) => Task.FromResult(snapshotDate);

    public Task<PagedResponse<InstrumentSummary>> ListAsync(
        InstrumentFilter filter, PagedRequest paging, SortOrder sort, CancellationToken cancellationToken)
    {
        LastList = (filter, paging, sort);
        return Task.FromResult(new PagedResponse<InstrumentSummary>([], paging.Page, paging.PageSize, 0));
    }

    public Task<InstrumentDetail?> GetAsync(Ticker ticker, CancellationToken cancellationToken) =>
        Task.FromResult(ticker.Value == "VBIAX"
            ? InstrumentDetail.From(Instrument.Create(ticker, Manifests.Attributes(Manifests.Entry("VBIAX")), new DateOnly(2026, 12, 5)))
            : null);

    public async Task<VersionedInstrument?> GetVersionedAsync(Ticker ticker, CancellationToken cancellationToken) =>
        await GetAsync(ticker, cancellationToken) is { } detail ? new VersionedInstrument(detail, "7") : null;

    public Task<IReadOnlyList<InstrumentDetail>> ListActiveAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<InstrumentDetail>>([]);

    public int Inactive { get; set; }

    public Task<int> CountInactiveAsync(CancellationToken cancellationToken) => Task.FromResult(Inactive);
}

/// <summary>Small synthetic manifests: valid entries shaped like the 2026-12-05 sample.</summary>
internal static class Manifests
{
    public static readonly DateOnly First = new(2026, 12, 5);
    public static readonly DateOnly Next = new(2027, 3, 1);

    public static ManifestInstrument Entry(string ticker, decimal expenseRatio = 0.07m) => new(
        ticker, "0002", $"Vanguard {ticker} Fund", "MutualFund", "MultiAsset", "Balanced", "Balanced", "Moderate Allocation",
        "Index", expenseRatio, new DateOnly(2025, 4, 29), 3, 3000, new DateOnly(2000, 11, 13), "ModerateAllocation", 60m, null,
        "https://investor.vanguard.com/investment-products/mutual-funds/profile/x",
        "https://personal1.vanguard.com/usa/ngf-next-gen-form-webapp/public/fund-literatures/0002",
        "https://personal1.vanguard.com/pub/Pdf/sp2.pdf");

    public static CatalogManifest Of(DateOnly date, params ManifestInstrument[] entries) => new(date, "test source", entries);

    public static InstrumentAttributes Attributes(ManifestInstrument e) => InstrumentAttributes.Create(
        e.VanguardFundId, e.Name, Vehicle.MutualFund, AssetClass.MultiAsset, e.VanguardStyle, e.VanguardType, e.VanguardCategory,
        ManagementStyle.Index, e.ExpenseRatioPercent, e.ExpenseRatioAsOf, e.VanguardRiskLevel, e.MinimumInitialInvestmentUsd,
        e.InceptionDate, HorizonClass.ModerateAllocation, e.EquitySharePercent, e.TargetYear, e.ProfileUrl, e.LiteratureUrl,
        e.SummaryProspectusUrl).Value;
}
