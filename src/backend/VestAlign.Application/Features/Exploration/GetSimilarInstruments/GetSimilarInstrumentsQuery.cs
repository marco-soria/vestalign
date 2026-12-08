using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Common;
using VestAlign.Domain.Embeddings;
using VestAlign.Domain.Recommendations;

namespace VestAlign.Application.Features.Exploration.GetSimilarInstruments;

public sealed record GetSimilarInstrumentsQuery(Guid AssessmentId, string Ticker) : IQuery<Result<SimilarInstrumentsResponse>>;

/// <summary>
/// Top 3 candidates by centroid cosine distance to the source fund, which must be the primary pick or in the shortlist.
/// Reads only: the stored recommendation is never changed (ADR-0002, ADR-0009).
/// </summary>
public sealed class GetSimilarInstrumentsQueryHandler(
    IRecommendationReadService recommendations, ICatalogCache catalog, IUsableChunkCache chunks, IExplorationQueries queries)
    : IQueryHandler<GetSimilarInstrumentsQuery, Result<SimilarInstrumentsResponse>>
{
    public const int Take = 3;

    public async Task<Result<SimilarInstrumentsResponse>> Handle(GetSimilarInstrumentsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (await recommendations.GetAsync(new AssessmentId(query.AssessmentId), cancellationToken) is not { } recommendation)
        {
            return Recommendation.NotFound;
        }

        var set = await chunks.GetAsync(cancellationToken);
        var scope = new ExplorationScope(recommendation, await catalog.GetActiveAsync(cancellationToken), set);
        var role = scope.RoleOf(query.Ticker);
        if (role == ExplorationRole.None)
        {
            return ExplorationErrors.InstrumentNotRecommended;
        }

        var candidates = scope.Candidates(excluded: query.Ticker);
        var sourceIds = scope.ChunkIdsOf([query.Ticker]);
        var matches = sourceIds.Count == 0
            ? []
            : await queries.SimilarAsync(sourceIds, scope.ChunkIdsOf(candidates), Take, cancellationToken);
        return new SimilarInstrumentsResponse(
            new ExplorationSource(query.Ticker, scope.RecommendedName(query.Ticker), role),
            sourceIds.Count > 0,
            scope.Items(matches),
            scope.CountWithoutChunks(candidates),
            set.Model,
            ChunkingPolicies.Current.Version,
            RiskTopics.Current.Version,
            Citation.Attribution,
            Disclaimer.Text);
    }
}
