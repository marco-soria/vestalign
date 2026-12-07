using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Prospectuses;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Prospectuses;

/// <summary>Prospectuses are catalog data, not user-owned: no <c>owner_id</c> filter (AGENTS.md rule 6 does not apply).</summary>
internal sealed class ProspectusReadService(VestAlignDbContext db) : IProspectusReadService
{
    public async Task<ProspectusResponse?> GetCurrentAsync(Ticker ticker, CancellationToken cancellationToken)
    {
        var document = await Current(ticker).SingleOrDefaultAsync(cancellationToken);
        return document is null ? null : ProspectusResponse.From(ticker, document);
    }

    public async Task<IReadOnlyDictionary<string, Guid>> GetCurrentDocumentIdsAsync(
        IReadOnlyCollection<string> tickers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tickers);
        // shortcut: reads every current document id (one per instrument, a few dozen rows) and filters in memory;
        // filter in SQL if the catalog grows to thousands of instruments.
        var rows = await db.Set<ProspectusDocument>().AsNoTracking()
            .Where(d => d.IsCurrent)
            .Join(db.Set<Instrument>(), d => d.InstrumentId, i => i.Id, (d, i) => new { i.Ticker, d.Id })
            .ToListAsync(cancellationToken);
        var wanted = tickers.ToHashSet(StringComparer.Ordinal);
        return rows.Where(r => wanted.Contains(r.Ticker.Value)).ToDictionary(r => r.Ticker.Value, r => r.Id.Value, StringComparer.Ordinal);
    }

    public async Task<ProspectusSectionResponse?> GetCurrentSectionAsync(Ticker ticker, SectionKind kind, CancellationToken cancellationToken)
    {
        var row = await Current(ticker)
            .SelectMany(d => d.Sections.Where(s => s.Kind == kind), (d, s) => new { d.Id, d.IngestedAt, s.Kind, s.Ordinal, s.Text, s.IsTruncated })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : new ProspectusSectionResponse(
                ticker.Value, row.Id.Value, row.Kind, row.Ordinal, row.Text, row.IsTruncated, ProspectusAttribution.For(row.IngestedAt));
    }

    private IQueryable<ProspectusDocument> Current(Ticker ticker) =>
        db.Set<ProspectusDocument>().AsNoTracking()
            .Where(d => d.IsCurrent && db.Set<Instrument>().Any(i => i.Id == d.InstrumentId && i.Ticker == ticker));
}
