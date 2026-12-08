using VestAlign.Application.Features.Recommendations;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.UnitTests.Features.Recommendations;

/// <summary>
/// In-memory rows with the unique assessment id; <see cref="RaceWinner"/> is inserted right before ours. Every row reads
/// with <see cref="AssessmentProfile"/> as its assessment's profile.
/// </summary>
internal sealed class FakeRecommendations : IRecommendationRepository, IRecommendationReadService
{
    public List<Recommendation> Rows { get; } = [];

    public Recommendation? RaceWinner { get; set; }

    public ProfileSnapshot AssessmentProfile { get; set; } = new(
        ProfileLevel.Balanced, 70, 50, BindingAxis.Both, HorizonBand.Y6_10,
        new ProfileDetails(ProfileLevel.Balanced, ProfileLevel.Balanced, ProfileLevel.Balanced, [], [], 4, 60m));

    public Task<bool> AddIfAbsentAsync(Recommendation recommendation, CancellationToken cancellationToken)
    {
        if (RaceWinner is { } winner && Rows.All(r => r.AssessmentId != winner.AssessmentId))
        {
            Rows.Add(winner);
        }

        if (Rows.Any(r => r.AssessmentId == recommendation.AssessmentId))
        {
            return Task.FromResult(false);
        }

        Rows.Add(recommendation);
        return Task.FromResult(true);
    }

    public Task<RecommendationResponse?> GetAsync(AssessmentId assessmentId, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.SingleOrDefault(r => r.AssessmentId == assessmentId) is { } r ? RecommendationResponse.From(r, AssessmentProfile, TestContextCatalog.Instance) : null);
}
