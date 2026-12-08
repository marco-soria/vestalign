using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Recommendations;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Recommendations;

/// <summary>Every query filters by the current user's <c>owner_id</c>; a user who is not provisioned owns nothing.</summary>
internal sealed class RecommendationReadService(VestAlignDbContext db, ICurrentUser currentUser, ContextCatalog contextCatalog) : IRecommendationReadService
{
    public async Task<RecommendationResponse?> GetAsync(AssessmentId assessmentId, CancellationToken cancellationToken)
    {
        if (await currentUser.GetUserIdAsync(cancellationToken) is not { } ownerId)
        {
            return null;
        }

        // One round trip: the narrative needs the assessment's profile next to the recommendation.
        var row = await (
                from recommendation in db.Set<Recommendation>().AsNoTracking()
                join assessment in db.Set<Assessment>().AsNoTracking() on recommendation.AssessmentId equals assessment.Id
                where recommendation.OwnerId == ownerId && assessment.OwnerId == ownerId && recommendation.AssessmentId == assessmentId
                select new { Recommendation = recommendation, assessment.Profile })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : RecommendationResponse.From(row.Recommendation, row.Profile, contextCatalog);
    }
}
