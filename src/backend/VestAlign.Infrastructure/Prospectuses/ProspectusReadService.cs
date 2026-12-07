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
