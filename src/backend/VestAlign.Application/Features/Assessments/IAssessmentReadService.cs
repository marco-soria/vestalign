using VestAlign.Application.Common.Paging;
using VestAlign.Domain.Assessments;

namespace VestAlign.Application.Features.Assessments;

/// <summary>
/// Reads of the current user's assessments, owner taken from <c>ICurrentUser</c>. A user who is not provisioned owns
/// nothing: null or an empty page.
/// </summary>
public interface IAssessmentReadService
{
    /// <summary>The assessment, or null when it does not exist or belongs to someone else.</summary>
    Task<AssessmentResponse?> GetAsync(AssessmentId id, CancellationToken cancellationToken);

    /// <summary>The latest completed assessment, or null when there is none.</summary>
    Task<AssessmentResponse?> GetCurrentAsync(CancellationToken cancellationToken);

    /// <summary>A page of summaries, ordered by <paramref name="sort"/>, then by id in the same direction.</summary>
    Task<PagedResponse<AssessmentSummary>> ListAsync(PagedRequest paging, SortOrder sort, CancellationToken cancellationToken);
}
