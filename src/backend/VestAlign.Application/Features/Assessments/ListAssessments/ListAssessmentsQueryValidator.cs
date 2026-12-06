using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Assessments.ListAssessments;

public sealed class ListAssessmentsQueryValidator : IValidator<ListAssessmentsQuery>
{
    public IReadOnlyList<FieldError> Validate(ListAssessmentsQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Paging.Validate(ListAssessmentsQuery.SortFields);
    }
}
