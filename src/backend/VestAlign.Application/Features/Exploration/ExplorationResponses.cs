using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.Features.Exploration;

/// <summary>A fund's role in the recommendation the exploration starts from, taken from the stored snapshot.</summary>
public enum ExplorationRole
{
    Primary,
    Shortlist,
    None,
}

/// <summary>The evidence of a result: the section and an excerpt of its best-matching chunk (citation cut rules).</summary>
public sealed record ExplorationMatch(SectionKind Section, string Excerpt);

/// <summary>One result. Rank only: distances are never exposed (Brief #18, ADR-0002).</summary>
public sealed record ExplorationItem(string Ticker, string Name, int Rank, ExplorationRole Role, ExplorationMatch Match);

/// <summary>The fund "similar" starts from.</summary>
public sealed record ExplorationSource(string Ticker, string Name, ExplorationRole Role);

/// <summary>
/// Eligible funds whose summary prospectus reads most like the source fund, computed on request and never stored.
/// <see cref="SourceHasCurrentEmbeddings"/> is false when the source fund itself has no usable chunk (then no items).
/// </summary>
public sealed record SimilarInstrumentsResponse(
    ExplorationSource Source,
    bool SourceHasCurrentEmbeddings,
    IReadOnlyList<ExplorationItem> Items,
    int ExcludedWithoutCurrentEmbeddings,
    string? Model,
    int ChunkingPolicyVersion,
    int RiskTopicsVersion,
    string Attribution,
    string Disclaimer);

/// <summary>Eligible funds whose summary prospectus discusses a risk topic most closely, computed on request.</summary>
public sealed record RiskTopicMatchesResponse(
    string Topic,
    IReadOnlyList<ExplorationItem> Items,
    int ExcludedWithoutCurrentEmbeddings,
    string? Model,
    int ChunkingPolicyVersion,
    int RiskTopicsVersion,
    string Attribution,
    string Disclaimer);

/// <summary>The risk topic codes in list order; the SPA owns the labels.</summary>
public sealed record RiskTopicsResponse(int Version, IReadOnlyList<string> Codes);
