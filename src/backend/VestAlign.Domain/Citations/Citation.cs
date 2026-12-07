using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.Citations;

/// <summary>The prospectus document a citation quotes: the one that was current when the recommendation was created.</summary>
public sealed record CitationDocument(Guid Id, string HashPrefix, DateTimeOffset IngestedAt, int PageCount, string Source)
{
    /// <summary>The fetched URL, or <c>Uploaded</c> for an admin upload.</summary>
    public static string SourceOf(ProspectusSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.Url ?? nameof(ProspectusSourceKind.Uploaded);
    }
}

/// <summary>A document and the text of the sections a citation policy asks for; absent kinds are missing in the document.</summary>
public sealed record CitedDocument(CitationDocument Document, IReadOnlyDictionary<SectionKind, string> Sections);

/// <summary>
/// One section of a recommended instrument's summary prospectus, chosen by rule (no search, no model). Missing data is a
/// status code, not an error: without a document only the summary prospectus link is cited.
/// </summary>
public sealed record Citation(
    SectionKind Section,
    string Status,
    string? Excerpt,
    bool Truncated,
    CitationDocument? Document,
    string SummaryProspectusUrl)
{
    public const string Included = "Citation.Included";
    public const string ProspectusNotIngested = "Citation.ProspectusNotIngested";
    public const string SectionMissing = "Citation.SectionMissing";

    public const string Attribution =
        "Excerpts from Vanguard summary prospectuses, quoted for educational purposes; read the full document at the linked source.";

    /// <summary>One citation per section of <paramref name="policy"/>, in policy order.</summary>
    public static IReadOnlyList<Citation> For(CitationPolicy policy, string summaryProspectusUrl, CitedDocument? document)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentException.ThrowIfNullOrWhiteSpace(summaryProspectusUrl);
        return [.. policy.Sections.Select(kind =>
        {
            if (document is null)
            {
                return new Citation(kind, ProspectusNotIngested, null, false, null, summaryProspectusUrl);
            }

            if (!document.Sections.TryGetValue(kind, out var text))
            {
                return new Citation(kind, SectionMissing, null, false, document.Document, summaryProspectusUrl);
            }

            var excerpt = ExcerptBuilder.Build(text, policy.ExcerptLimit, policy.MinimumSentenceKeep);
            return new Citation(kind, Included, excerpt.Text, excerpt.Truncated, document.Document, summaryProspectusUrl);
        })];
    }
}
