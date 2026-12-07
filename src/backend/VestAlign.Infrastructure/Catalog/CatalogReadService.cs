using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Common.Paging;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Catalog.ListInstruments;
using VestAlign.Domain.Catalog;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Catalog;

/// <summary>The catalog is shared reference data, not user-owned: no <c>owner_id</c> filter (AGENTS.md rule 6 does not apply).</summary>
internal sealed class CatalogReadService(VestAlignDbContext db) : ICatalogReadService
{
    public async Task<DateOnly?> GetLatestSnapshotDateAsync(CancellationToken cancellationToken) =>
        await db.Set<CatalogSnapshot>().AsNoTracking()
            .OrderByDescending(s => s.SnapshotDate)
            .Select(s => (DateOnly?)s.SnapshotDate)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedResponse<InstrumentSummary>> ListAsync(
        InstrumentFilter filter, PagedRequest paging, SortOrder sort, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(paging);
        ArgumentNullException.ThrowIfNull(sort);
        var query = db.Set<Instrument>().AsNoTracking().Where(i => i.IsActive == filter.Active);
        if (filter.AssetClass is { } assetClass)
        {
            query = query.Where(i => i.Attributes.AssetClass == assetClass);
        }

        if (filter.MaxRiskLevel is { } maxRiskLevel)
        {
            query = query.Where(i => i.Attributes.RiskLevel <= maxRiskLevel);
        }

        var total = await query.CountAsync(cancellationToken);
        // Tickers are unique, so the ticker tie-breaker keeps pages stable when the sort field ties.
        var ordered = (sort.Field, sort.Descending) switch
        {
            (ListInstrumentsQuery.Ticker, false) => query.OrderBy(i => i.Ticker),
            (ListInstrumentsQuery.Ticker, true) => query.OrderByDescending(i => i.Ticker),
            (ListInstrumentsQuery.ExpenseRatio, false) => query.OrderBy(i => i.Attributes.ExpenseRatioPercent).ThenBy(i => i.Ticker),
            (ListInstrumentsQuery.ExpenseRatio, true) => query.OrderByDescending(i => i.Attributes.ExpenseRatioPercent).ThenByDescending(i => i.Ticker),
            (ListInstrumentsQuery.RiskLevel, false) => query.OrderBy(i => i.Attributes.RiskLevel).ThenBy(i => i.Ticker),
            (ListInstrumentsQuery.RiskLevel, true) => query.OrderByDescending(i => i.Attributes.RiskLevel).ThenByDescending(i => i.Ticker),
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort.Field, "The sort field is not whitelisted."),
        };
        var rows = await ordered
            .Skip(paging.Skip).Take(paging.PageSize)
            .Select(i => new
            {
                i.Ticker,
                i.Attributes.Name,
                i.Attributes.Vehicle,
                i.Attributes.AssetClass,
                i.Attributes.VanguardCategory,
                i.Attributes.RiskLevel,
                i.Attributes.ExpenseRatioPercent,
                i.IsActive,
            })
            .ToListAsync(cancellationToken);
        return new PagedResponse<InstrumentSummary>(
            [.. rows.Select(r => new InstrumentSummary(
                r.Ticker.Value, r.Name, r.Vehicle, r.AssetClass, r.VanguardCategory, r.RiskLevel, r.ExpenseRatioPercent, r.IsActive))],
            paging.Page,
            paging.PageSize,
            total);
    }

    public async Task<InstrumentDetail?> GetAsync(Ticker ticker, CancellationToken cancellationToken)
    {
        var instrument = await db.Set<Instrument>().AsNoTracking().SingleOrDefaultAsync(i => i.Ticker == ticker, cancellationToken);
        return instrument is null ? null : InstrumentDetail.From(instrument);
    }

    public async Task<VersionedInstrument?> GetVersionedAsync(Ticker ticker, CancellationToken cancellationToken)
    {
        var row = await db.Set<Instrument>().AsNoTracking()
            .Where(i => i.Ticker == ticker)
            .Select(i => new { Instrument = i, Version = EF.Property<uint>(i, InstrumentConfiguration.VersionProperty) })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : new VersionedInstrument(InstrumentDetail.From(row.Instrument), row.Version.ToString(CultureInfo.InvariantCulture));
    }

    public async Task<IReadOnlyList<InstrumentDetail>> ListActiveAsync(CancellationToken cancellationToken)
    {
        var instruments = await db.Set<Instrument>().AsNoTracking().Where(i => i.IsActive).OrderBy(i => i.Ticker).ToListAsync(cancellationToken);
        return [.. instruments.Select(InstrumentDetail.From)];
    }

    public Task<int> CountInactiveAsync(CancellationToken cancellationToken) =>
        db.Set<Instrument>().CountAsync(i => !i.IsActive, cancellationToken);
}
