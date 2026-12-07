using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Common;
using VestAlign.Domain.Recommendations;

namespace VestAlign.Application.Features.Recommendations.GetRecommendation;

public sealed record GetRecommendationQuery(Guid AssessmentId) : IQuery<Result<RecommendationResponse>>;

/// <summary>Reads only; a foreign assessment's recommendation is <see cref="Recommendation.NotFound"/>, never 403.</summary>
public sealed class GetRecommendationQueryHandler(IRecommendationReadService recommendations)
    : IQueryHandler<GetRecommendationQuery, Result<RecommendationResponse>>
{
    public async Task<Result<RecommendationResponse>> Handle(GetRecommendationQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await recommendations.GetAsync(new AssessmentId(query.AssessmentId), cancellationToken) is { } recommendation
            ? recommendation
            : Recommendation.NotFound;
    }
}
