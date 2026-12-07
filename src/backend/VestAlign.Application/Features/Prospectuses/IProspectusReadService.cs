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

    /// <summary>
    /// The current document of every instrument that has one, by ticker, with its hash and the text of the given section
    /// kinds (absent kinds are missing in the document). Feeds the chunker (ADR-0009).
    /// </summary>
    Task<IReadOnlyList<CurrentDocumentSections>> GetCurrentSectionsAsync(
        IReadOnlyCollection<SectionKind> kinds, CancellationToken cancellationToken);

    /// <summary>One section of the current document, or null when there is no such section or no current document.</summary>
    Task<ProspectusSectionResponse?> GetCurrentSectionAsync(Ticker ticker, SectionKind kind, CancellationToken cancellationToken);
}

/// <summary>An instrument's current prospectus: its ticker, the document hash and the text of some section kinds.</summary>
public sealed record CurrentDocumentSections(Ticker Ticker, DocumentHash Hash, IReadOnlyDictionary<SectionKind, string> Sections);
