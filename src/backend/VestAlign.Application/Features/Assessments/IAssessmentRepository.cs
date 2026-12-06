using VestAlign.Domain.Assessments;

namespace VestAlign.Application.Features.Assessments;

/// <summary>Writes of the <see cref="Assessment"/> aggregate. Assessments are immutable: add only.</summary>
public interface IAssessmentRepository
{
    void Add(Assessment assessment);
}
