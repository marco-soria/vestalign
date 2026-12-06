using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Abstractions.Authentication;
using VestAlign.Application.Common.Paging;
using VestAlign.Application.Features.Assessments;
using VestAlign.Application.Features.Assessments.ListAssessments;
using VestAlign.Domain.Assessments;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Assessments;

/// <summary>Every query filters by the current user's <c>owner_id</c>; a user who is not provisioned owns nothing.</summary>
internal sealed class AssessmentReadService(VestAlignDbContext db, ICurrentUser currentUser) : IAssessmentReadService
{
    public async Task<AssessmentResponse?> GetAsync(AssessmentId id, CancellationToken cancellationToken)
    {
        if (await currentUser.GetUserIdAsync(cancellationToken) is not { } ownerId)
        {
            return null;
        }

        var assessment = await db.Set<Assessment>().AsNoTracking()
            .SingleOrDefaultAsync(a => a.OwnerId == ownerId && a.Id == id, cancellationToken);
        return assessment is null ? null : AssessmentResponse.From(assessment);
    }

    public async Task<AssessmentResponse?> GetCurrentAsync(CancellationToken cancellationToken)
    {
        if (await currentUser.GetUserIdAsync(cancellationToken) is not { } ownerId)
        {
            return null;
        }

        var assessment = await db.Set<Assessment>().AsNoTracking()
            .Where(a => a.OwnerId == ownerId)
            .OrderByDescending(a => a.CompletedAt).ThenByDescending(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return assessment is null ? null : AssessmentResponse.From(assessment);
    }

    public async Task<PagedResponse<AssessmentSummary>> ListAsync(
        PagedRequest paging, SortOrder sort, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(paging);
        ArgumentNullException.ThrowIfNull(sort);
        if (await currentUser.GetUserIdAsync(cancellationToken) is not { } ownerId)
        {
            return new PagedResponse<AssessmentSummary>([], paging.Page, paging.PageSize, 0);
        }

        var owned = db.Set<Assessment>().AsNoTracking().Where(a => a.OwnerId == ownerId);
        var total = await owned.CountAsync(cancellationToken);
        // Only completedAt is whitelisted; the id tie-breaker keeps pages stable when timestamps are equal.
        var ordered = sort.Field switch
        {
            ListAssessmentsQuery.CompletedAt when sort.Descending =>
                owned.OrderByDescending(a => a.CompletedAt).ThenByDescending(a => a.Id),
            ListAssessmentsQuery.CompletedAt => owned.OrderBy(a => a.CompletedAt).ThenBy(a => a.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort.Field, "The sort field is not whitelisted."),
        };
        var rows = await ordered
            .Skip(paging.Skip).Take(paging.PageSize)
            .Select(a => new { a.Id, a.CompletedAt, a.Profile.Profile, a.PolicyVersion })
            .ToListAsync(cancellationToken);
        return new PagedResponse<AssessmentSummary>(
            [.. rows.Select(r => new AssessmentSummary(r.Id.Value, r.CompletedAt, r.Profile, r.PolicyVersion))],
            paging.Page,
            paging.PageSize,
            total);
    }
}
