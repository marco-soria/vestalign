using VestAlign.Domain.Common;
using VestAlign.Domain.Users;

namespace VestAlign.Domain.Assessments;

/// <summary>Raised once when an assessment is completed. Ids only: never answers or scores.</summary>
public sealed record AssessmentCompleted(AssessmentId AssessmentId, UserId OwnerId) : IDomainEvent;
