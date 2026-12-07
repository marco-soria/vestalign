using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.Citations;

/// <summary>
/// Which prospectus sections a recommended instrument cites, in order, and how long an excerpt may be. A cut at a
/// sentence end must keep at least <see cref="MinimumSentenceKeep"/> characters, else the excerpt is cut at a space.
/// </summary>
public sealed record CitationPolicy(int Version, IReadOnlyList<SectionKind> Sections, int ExcerptLimit, int MinimumSentenceKeep);

/// <summary>Every citation policy ever published. Add a version next to the others; never edit one.</summary>
public static class CitationPolicies
{
    /// <summary>Baseline 5 item 5.</summary>
    public static CitationPolicy V1 { get; } = new(1, [SectionKind.InvestmentObjective, SectionKind.PrincipalRisks], 500, 200);

    public static CitationPolicy Current => V1;
}
