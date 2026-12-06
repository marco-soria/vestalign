using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Assessments.GetAssessment;

/// <summary>Another user's assessment is <see cref="Assessment.NotFound"/>, never 403: no existence leak.</summary>
public sealed class GetAssessmentQueryHandler(IAssessmentReadService assessments)
    : IQueryHandler<GetAssessmentQuery, Result<AssessmentResponse>>
{
    public async Task<Result<AssessmentResponse>> Handle(GetAssessmentQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await assessments.GetAsync(new AssessmentId(query.Id), cancellationToken) is { } assessment
            ? assessment
            : Assessment.NotFound;
    }
}
