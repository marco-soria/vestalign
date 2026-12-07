using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Recommendations.CreateRecommendation;

/// <summary>Creates the recommendation of one of the caller's assessments once; afterwards returns the existing one.</summary>
public sealed record CreateRecommendationCommand(Guid AssessmentId) : ICommand<Result<CreateRecommendationResponse>>;

public enum RecommendationOutcome
{
    Created,
    Existing,
}

public sealed record CreateRecommendationResponse(RecommendationOutcome Outcome, RecommendationResponse Recommendation);
