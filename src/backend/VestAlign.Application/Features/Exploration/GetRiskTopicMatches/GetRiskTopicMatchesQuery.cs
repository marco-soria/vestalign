using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Common;
using VestAlign.Domain.Embeddings;
using VestAlign.Domain.Recommendations;

namespace VestAlign.Application.Features.Exploration.GetRiskTopicMatches;

public sealed record GetRiskTopicMatchesQuery(Guid AssessmentId, string Code) : IQuery<Result<RiskTopicMatchesResponse>>;

/// <summary>Top 5 candidates by their chunk closest to the topic vector. Reads only (ADR-0002, ADR-0009).</summary>
public sealed class GetRiskTopicMatchesQueryHandler(
    IRecommendationReadService recommendations, ICatalogCache catalog, IUsableChunkCache chunks, IExplorationQueries queries)
    : IQueryHandler<GetRiskTopicMatchesQuery, Result<RiskTopicMatchesResponse>>
{
    public const int Take = 5;

    public async Task<Result<RiskTopicMatchesResponse>> Handle(GetRiskTopicMatchesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (await recommendations.GetAsync(new AssessmentId(query.AssessmentId), cancellationToken) is not { } recommendation)
        {
            return Recommendation.NotFound;
        }

        if (!RiskTopics.Current.Topics.Any(t => t.Code == query.Code))
        {
            return ExplorationErrors.RiskTopicNotFound;
        }

        var set = await chunks.GetAsync(cancellationToken);
        var scope = new ExplorationScope(recommendation, await catalog.GetActiveAsync(cancellationToken), set);
        var candidates = scope.Candidates();
        var candidateIds = scope.ChunkIdsOf(candidates);
        var matches = candidateIds.Count == 0 ? [] : await queries.TopicAsync(query.Code, candidateIds, Take, cancellationToken);
        return new RiskTopicMatchesResponse(
            query.Code,
            scope.Items(matches),
            scope.CountWithoutChunks(candidates),
            set.Model,
            ChunkingPolicies.Current.Version,
            RiskTopics.Current.Version,
            Citation.Attribution,
            Disclaimer.Text);
    }
}
