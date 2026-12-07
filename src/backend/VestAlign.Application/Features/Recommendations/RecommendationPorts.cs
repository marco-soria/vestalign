using VestAlign.Domain.Assessments;
using VestAlign.Domain.Recommendations;

namespace VestAlign.Application.Features.Recommendations;

/// <summary>Writes of the <see cref="Recommendation"/> aggregate. Recommendations are immutable: add only.</summary>
public interface IRecommendationRepository
{
    /// <summary>
    /// Inserts the recommendation unless its assessment already has one, immediately and race-safe. False when a
    /// concurrent first request won: read the existing one with <see cref="IRecommendationReadService.GetAsync"/>.
    /// </summary>
    Task<bool> AddIfAbsentAsync(Recommendation recommendation, CancellationToken cancellationToken);
}

/// <summary>Reads of the current user's recommendations, owner taken from <c>ICurrentUser</c>.</summary>
public interface IRecommendationReadService
{
    /// <summary>The recommendation of the assessment, or null when there is none or it belongs to someone else.</summary>
    Task<RecommendationResponse?> GetAsync(AssessmentId assessmentId, CancellationToken cancellationToken);
}
