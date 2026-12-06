using VestAlign.Application.Features.Assessments;
using VestAlign.Domain.Assessments;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Assessments;

internal sealed class AssessmentRepository(VestAlignDbContext db) : IAssessmentRepository
{
    public void Add(Assessment assessment) => db.Set<Assessment>().Add(assessment);
}
