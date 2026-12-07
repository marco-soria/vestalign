using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.Features.Prospectuses;

/// <summary>Reads of the current prospectus. Prospectuses are catalog data, not user-owned: no owner filter.</summary>
public interface IProspectusReadService
{
    /// <summary>The current document's metadata, or null when the ticker has none (unknown ticker or not ingested).</summary>
    Task<ProspectusResponse?> GetCurrentAsync(Ticker ticker, CancellationToken cancellationToken);

    /// <summary>The current document id of each given ticker that has one, in one query; tickers without one are absent.</summary>
    Task<IReadOnlyDictionary<string, Guid>> GetCurrentDocumentIdsAsync(IReadOnlyCollection<string> tickers, CancellationToken cancellationToken);

    /// <summary>
    /// The given documents, current or not, with the text of the given section kinds, in one query; ids that do not exist
    /// are absent. Feeds the citations of a new recommendation.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, CitedDocument>> GetSectionsAsync(
        IReadOnlyCollection<Guid> documentIds, IReadOnlyCollection<SectionKind> kinds, CancellationToken cancellationToken);

    /// <summary>One section of the current document, or null when there is no such section or no current document.</summary>
    Task<ProspectusSectionResponse?> GetCurrentSectionAsync(Ticker ticker, SectionKind kind, CancellationToken cancellationToken);
}
