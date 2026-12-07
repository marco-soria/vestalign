namespace VestAlign.Domain.Prospectuses;

/// <summary>A finding that does not fail an ingestion: <see cref="ProspectusErrors.CitationSectionMissing"/> or
/// <see cref="ProspectusErrors.SectionTruncated"/> for <see cref="Kind"/>.</summary>
public sealed record ProspectusWarning(string Code, SectionKind Kind)
{
    /// <summary>The sections citations need (ADR-0007).</summary>
    public static readonly IReadOnlyList<SectionKind> CitationKinds = [SectionKind.InvestmentObjective, SectionKind.PrincipalRisks];

    /// <summary>The kinds not in <paramref name="sections"/>, in enum order.</summary>
    public static IReadOnlyList<SectionKind> Missing(IEnumerable<ProspectusSection> sections)
    {
        var found = sections.Select(s => s.Kind).ToHashSet();
        return [.. Enum.GetValues<SectionKind>().Where(kind => !found.Contains(kind))];
    }

    /// <summary>Missing citation sections first, then truncated sections in document order.</summary>
    public static IReadOnlyList<ProspectusWarning> For(IReadOnlyCollection<ProspectusSection> sections)
    {
        var missing = Missing(sections);
        return
        [
            .. CitationKinds.Where(missing.Contains).Select(kind => new ProspectusWarning(ProspectusErrors.CitationSectionMissing, kind)),
            .. sections.Where(s => s.IsTruncated).OrderBy(s => s.Ordinal)
                .Select(s => new ProspectusWarning(ProspectusErrors.SectionTruncated, s.Kind)),
        ];
    }
}
