using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Recommendations;

namespace VestAlign.Application.Features.Recommendations;

/// <summary>
/// A recommendation snapshot: codes and numbers, which the SPA words (ADR-0002). The one exception is
/// <see cref="Narrative"/>: server-written text, rendered on read by <see cref="TemplateNarrator"/> from the stored
/// facts, so it and the precomputed context paragraph (ADR-0010) form one auditable artifact; <see cref="Disclaimer"/> goes with it. The
/// attribution names the catalog snapshot the recommendation was computed from and the source of the citations. A
/// recommendation created before citations has <c>citations: null</c> per instrument and
/// <see cref="RecommendationReasonCodes.CitationsUnavailable"/>.
/// </summary>
public sealed record RecommendationResponse(
    Guid Id,
    Guid AssessmentId,
    DateTimeOffset CreatedAt,
    RecommendationProfile Profile,
    int EvaluationYear,
    PolicyVersions PolicyVersions,
    int? CitationPolicyVersion,
    DateOnly CatalogSnapshotDate,
    RankedInstrument? Primary,
    IReadOnlyList<RankedInstrument> Shortlist,
    IReadOnlyList<string> Notices,
    RecommendationCounts Counts,
    IReadOnlyList<InstrumentOutcome> Outcomes,
    string Attribution,
    string Disclaimer,
    NarrativeResponse Narrative)
{
    /// <summary>
    /// The response of <paramref name="recommendation"/>; <paramref name="assessment"/> is its assessment's profile and
    /// <paramref name="contextCatalog"/> the loaded context catalog.
    /// </summary>
    public static RecommendationResponse From(Recommendation recommendation, ProfileSnapshot assessment, ContextCatalog contextCatalog)
    {
        ArgumentNullException.ThrowIfNull(recommendation);
        var details = recommendation.Details;
        return new RecommendationResponse(
            recommendation.Id.Value,
            recommendation.AssessmentId.Value,
            recommendation.CreatedAt,
            recommendation.Profile,
            recommendation.EvaluationYear,
            new PolicyVersions(recommendation.SuitabilityPolicyVersion, recommendation.CatalogPolicyVersion),
            recommendation.CitationPolicyVersion,
            recommendation.CatalogSnapshotDate,
            details.Primary,
            details.Shortlist,
            recommendation.CitationPolicyVersion is null ? [.. details.Notices, RecommendationReasonCodes.CitationsUnavailable] : details.Notices,
            details.Counts,
            details.Outcomes,
            $"{CatalogAttribution.For(recommendation.CatalogSnapshotDate)} {Citation.Attribution}",
            Domain.Common.Disclaimer.Text,
            TemplateNarrator.Narrate(assessment, recommendation, contextCatalog));
    }
}

public sealed record PolicyVersions(int Suitability, int Catalog);
