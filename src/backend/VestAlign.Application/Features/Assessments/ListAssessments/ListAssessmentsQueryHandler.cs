using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Common.Paging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Assessments.ListAssessments;

public sealed class ListAssessmentsQueryHandler(IAssessmentReadService assessments)
    : IQueryHandler<ListAssessmentsQuery, Result<PagedResponse<AssessmentSummary>>>
{
    public async Task<Result<PagedResponse<AssessmentSummary>>> Handle(ListAssessmentsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var sort = SortOrder.Parse(query.Paging.Sort ?? ListAssessmentsQuery.DefaultSort);
        return await assessments.ListAsync(query.Paging, sort, cancellationToken);
    }
}
