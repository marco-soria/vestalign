using VestAlign.Domain.Catalog;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.Features.Prospectuses;

public enum IngestionStatus
{
    /// <summary>A new document became current.</summary>
    Created,

    /// <summary>The file is the current document: nothing changed.</summary>
    Unchanged,

    /// <summary>The file is an older document of the instrument: it became current again, no new rows.</summary>
    Reinstated,
}

/// <summary>The outcome of an ingestion. Never contains section text. Sections in document order (a database load is unordered).</summary>
public sealed record IngestionResponse(
    string Ticker,
    Guid DocumentId,
    string HashPrefix,
    int PageCount,
    IReadOnlyList<SectionKind> SectionsFound,
    IReadOnlyList<SectionKind> MissingKinds,
    IReadOnlyList<ProspectusWarning> Warnings,
    IngestionStatus Status)
{
    public static IngestionResponse From(Ticker ticker, ProspectusDocument document, IngestionStatus status)
    {
        ArgumentNullException.ThrowIfNull(ticker);
        ArgumentNullException.ThrowIfNull(document);
        return new IngestionResponse(
            ticker.Value, document.Id.Value, document.Hash.Prefix, document.PageCount, [.. document.Sections.OrderBy(s => s.Ordinal).Select(s => s.Kind)],
            document.MissingKinds, document.Warnings, status);
    }
}

public sealed record SectionSummary(SectionKind Kind, int Ordinal, int Length, bool IsTruncated);

/// <summary>The current prospectus without section text (text is admin-only until citations, #15).</summary>
public sealed record ProspectusResponse(
    string Ticker,
    Guid DocumentId,
    string Hash,
    int PageCount,
    ProspectusSourceKind Source,
    string? SourceUrl,
    DateTimeOffset IngestedAt,
    IReadOnlyList<SectionSummary> Sections,
    IReadOnlyList<SectionKind> MissingKinds,
    IReadOnlyList<ProspectusWarning> Warnings,
    string Attribution)
{
    public static ProspectusResponse From(Ticker ticker, ProspectusDocument document)
    {
        ArgumentNullException.ThrowIfNull(ticker);
        ArgumentNullException.ThrowIfNull(document);
        return new ProspectusResponse(
            ticker.Value, document.Id.Value, document.Hash.Value, document.PageCount, document.Source.Kind, document.Source.Url,
            document.IngestedAt, [.. document.Sections.OrderBy(s => s.Ordinal).Select(s => new SectionSummary(s.Kind, s.Ordinal, s.Text.Length, s.IsTruncated))],
            document.MissingKinds, document.Warnings, ProspectusAttribution.For(document.IngestedAt));
    }
}

public sealed record ProspectusSectionResponse(
    string Ticker, Guid DocumentId, SectionKind Kind, int Ordinal, string Text, bool IsTruncated, string Attribution);
