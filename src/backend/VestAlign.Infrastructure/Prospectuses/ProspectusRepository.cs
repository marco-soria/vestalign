using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Prospectuses;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Prospectuses;

/// <summary>Prospectuses are catalog data, not user-owned: no <c>owner_id</c> filter (AGENTS.md rule 6 does not apply).</summary>
internal sealed class ProspectusRepository(VestAlignDbContext db) : IProspectusRepository
{
    public Task<ProspectusDocument?> GetCurrentAsync(InstrumentId instrumentId, CancellationToken cancellationToken) =>
        db.Set<ProspectusDocument>().SingleOrDefaultAsync(d => d.InstrumentId == instrumentId && d.IsCurrent, cancellationToken);

    public Task<ProspectusDocument?> GetByHashAsync(InstrumentId instrumentId, DocumentHash hash, CancellationToken cancellationToken) =>
        db.Set<ProspectusDocument>().SingleOrDefaultAsync(d => d.InstrumentId == instrumentId && d.Hash == hash, cancellationToken);

    public void Add(ProspectusDocument document) => db.Set<ProspectusDocument>().Add(document);
}
