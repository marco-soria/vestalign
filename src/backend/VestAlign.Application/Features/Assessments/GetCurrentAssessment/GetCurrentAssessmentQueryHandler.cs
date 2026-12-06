using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Assessments.GetCurrentAssessment;

/// <summary>The latest completed assessment is the current profile.</summary>
public sealed class GetCurrentAssessmentQueryHandler(IAssessmentReadService assessments)
    : IQueryHandler<GetCurrentAssessmentQuery, Result<AssessmentResponse>>
{
    public async Task<Result<AssessmentResponse>> Handle(GetCurrentAssessmentQuery query, CancellationToken cancellationToken) =>
        await assessments.GetCurrentAsync(cancellationToken) is { } assessment ? assessment : Assessment.NoneCompleted;
}
