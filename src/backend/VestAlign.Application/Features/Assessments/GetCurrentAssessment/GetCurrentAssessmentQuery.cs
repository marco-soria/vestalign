using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Assessments.GetCurrentAssessment;

public sealed record GetCurrentAssessmentQuery : IQuery<Result<AssessmentResponse>>;
