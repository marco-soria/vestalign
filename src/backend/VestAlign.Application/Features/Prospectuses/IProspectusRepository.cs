using VestAlign.Domain.Catalog;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.Features.Prospectuses;

/// <summary>Writes of the <see cref="ProspectusDocument"/> aggregate. Documents are never deleted.</summary>
public interface IProspectusRepository
{
    /// <summary>The current document of the instrument with its sections, tracked; null before the first ingestion.</summary>
    Task<ProspectusDocument?> GetCurrentAsync(InstrumentId instrumentId, CancellationToken cancellationToken);

    /// <summary>The instrument's document with this hash, current or not, tracked; null when it was never ingested.</summary>
    Task<ProspectusDocument?> GetByHashAsync(InstrumentId instrumentId, DocumentHash hash, CancellationToken cancellationToken);

    void Add(ProspectusDocument document);
}
