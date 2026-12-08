using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Domain.Recommendations;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Recommendations;

internal sealed class RecommendationRepository(VestAlignDbContext db) : IRecommendationRepository
{
    /// <summary>
    /// Written at once, outside the unit of work: ON CONFLICT turns a concurrent first request for the same assessment
    /// into "not inserted" instead of a unique violation that would fail the request.
    /// </summary>
    public async Task<bool> AddIfAbsentAsync(Recommendation recommendation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(recommendation);
        var r = recommendation;
        var details = JsonSerializer.Serialize(r.Details, RecommendationConfiguration.Json);
        var inserted = await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO vestalign.recommendations (
                id, owner_id, assessment_id, created_at, evaluation_year, suitability_policy_version, catalog_policy_version,
                catalog_snapshot_date, profile, horizon_band, max_instrument_risk, target_equity_share, primary_ticker, citation_policy_version,
                narrative_template_version, details)
            VALUES (
                {r.Id.Value}, {r.OwnerId.Value}, {r.AssessmentId.Value}, {r.CreatedAt}, {r.EvaluationYear}, {r.SuitabilityPolicyVersion},
                {r.CatalogPolicyVersion}, {r.CatalogSnapshotDate}, {r.Profile.Level.ToString()}, {r.Profile.HorizonBand.ToString()},
                {r.Profile.MaxInstrumentRisk}, {r.Profile.TargetEquityShare}, {r.PrimaryTicker}, {r.CitationPolicyVersion},
                {r.NarrativeTemplateVersion}, {details}::jsonb)
            ON CONFLICT (assessment_id) DO NOTHING
            """,
            cancellationToken);
        return inserted == 1;
    }
}
