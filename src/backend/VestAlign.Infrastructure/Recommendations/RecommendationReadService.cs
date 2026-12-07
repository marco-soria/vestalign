using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Recommendations;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Recommendations;

/// <summary>Every query filters by the current user's <c>owner_id</c>; a user who is not provisioned owns nothing.</summary>
internal sealed class RecommendationReadService(VestAlignDbContext db, ICurrentUser currentUser) : IRecommendationReadService
{
    public async Task<RecommendationResponse?> GetAsync(AssessmentId assessmentId, CancellationToken cancellationToken)
    {
        if (await currentUser.GetUserIdAsync(cancellationToken) is not { } ownerId)
        {
            return null;
        }

        var recommendation = await db.Set<Recommendation>().AsNoTracking()
            .SingleOrDefaultAsync(r => r.OwnerId == ownerId && r.AssessmentId == assessmentId, cancellationToken);
        return recommendation is null ? null : RecommendationResponse.From(recommendation);
    }
}
