using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.UnitTests.Recommendations;
using VestAlign.Domain.UnitTests.Suitability;
using VestAlign.Domain.Users;

namespace VestAlign.Application.UnitTests.Features.Recommendations;

/// <summary>
/// An assessment scored from persona answers (policy v1) and its recommendation over the 2026-12-05 seed, evaluation
/// year 2026, as the golden ranking cases compute it.
/// </summary>
internal static class NarrativeCases
{
    public static (ProfileSnapshot Assessment, Recommendation Recommendation) Create(
        string answers, IReadOnlyCollection<InstrumentSnapshot>? instruments = null, int templateVersion = 1)
    {
        var result = TestAnswers.Evaluate(answers);
        instruments ??= TestSnapshots.Seed;
        var recommendation = Recommendation.Evaluate(
                new UserId(Guid.CreateVersion7()),
                AssessmentId.New(),
                result.PolicyVersion,
                new RecommendationProfile(
                    result.Profile, result.HorizonBand, result.Parameters.MaxInstrumentRisk.Value, result.Parameters.TargetEquityShare.Percent),
                CatalogPolicies.V1,
                new DateOnly(2026, 12, 5),
                2026,
                instruments,
                0,
                new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero),
                templateVersion)
            .Cite(CitationPolicies.V1, new Dictionary<Guid, CitedDocument>(),
                instruments.ToDictionary(i => i.Ticker, i => $"https://example.test/{i.Ticker}.pdf", StringComparer.Ordinal));
        return (ProfileSnapshot.From(result), recommendation);
    }

    /// <summary>Narrated with the fixed <see cref="TestContextCatalog"/> unless <paramref name="catalog"/> is given.</summary>
    public static NarrativeResponse Narrate(
        string answers, IReadOnlyCollection<InstrumentSnapshot>? instruments = null, ContextCatalog? catalog = null)
    {
        var (assessment, recommendation) = Create(answers, instruments);
        return TemplateNarrator.Narrate(assessment, recommendation, catalog ?? TestContextCatalog.Instance);
    }
}
