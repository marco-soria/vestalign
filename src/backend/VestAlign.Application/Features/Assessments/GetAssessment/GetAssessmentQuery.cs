using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Assessments.GetAssessment;

public sealed record GetAssessmentQuery(Guid Id) : IQuery<Result<AssessmentResponse>>;
