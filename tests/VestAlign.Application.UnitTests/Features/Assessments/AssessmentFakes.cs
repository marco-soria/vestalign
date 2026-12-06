using VestAlign.Application.Common.Paging;
using VestAlign.Application.Features.Assessments;
using VestAlign.Domain.Assessments;

namespace VestAlign.Application.UnitTests.Features.Assessments;

internal sealed class FakeAssessmentRepository : IAssessmentRepository
{
    public List<Assessment> Added { get; } = [];

    public void Add(Assessment assessment) => Added.Add(assessment);
}

/// <summary>Owns nothing: every read is empty.</summary>
internal sealed class FakeAssessmentReadService : IAssessmentReadService
{
    public Task<AssessmentResponse?> GetAsync(AssessmentId id, CancellationToken cancellationToken) =>
        Task.FromResult<AssessmentResponse?>(null);

    public Task<AssessmentResponse?> GetCurrentAsync(CancellationToken cancellationToken) =>
        Task.FromResult<AssessmentResponse?>(null);

    public Task<PagedResponse<AssessmentSummary>> ListAsync(PagedRequest paging, SortOrder sort, CancellationToken cancellationToken) =>
        Task.FromResult(new PagedResponse<AssessmentSummary>([], paging.Page, paging.PageSize, 0));
}
