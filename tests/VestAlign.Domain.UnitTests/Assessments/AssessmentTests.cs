using VestAlign.Domain.Assessments;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.UnitTests.Suitability;
using VestAlign.Domain.Users;

namespace VestAlign.Domain.UnitTests.Assessments;

public sealed class AssessmentTests
{
    private const string Persona = "Y1_2 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED";
    private static readonly UserId Owner = UserId.New();
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Complete_ValidAnswers_StoresTheScorerResultAndAnswers()
    {
        var expected = TestAnswers.Evaluate(Persona);

        var assessment = Assessment.Complete(Owner, SuitabilityPolicies.V1, TestAnswers.Valid(Persona), Now);

        Assert.Equal((Owner, 1, Now), (assessment.OwnerId, assessment.PolicyVersion, assessment.CompletedAt));
        Assert.NotEqual(Guid.Empty, assessment.Id.Value);
        Assert.Equal(ProfileSnapshot.From(expected) with { Details = assessment.Profile.Details }, assessment.Profile);
        var details = assessment.Profile.Details;
        Assert.Equal(
            (expected.CapacityLevel, expected.ToleranceLevel, expected.CappedCapacityLevel),
            (details.CapacityLevel, details.ToleranceLevel, details.CappedCapacityLevel));
        Assert.Equal(expected.AppliedCaps, details.AppliedCaps);
        Assert.Equal(expected.Notices, details.Notices);
        Assert.Equal((3, 40m), (details.MaxInstrumentRisk, details.TargetEquityShare));
        Assert.Equal(
            SuitabilityPolicies.V1.Questions.Select(q => q.Code.Value),
            assessment.Answers.Select(a => a.QuestionCode));
        Assert.Equal("Y1_2", assessment.Answers[0].OptionCode);
    }

    [Fact]
    public void Complete_ValidAnswers_RaisesAssessmentCompletedOnce()
    {
        var assessment = Assessment.Complete(Owner, SuitabilityPolicies.V1, TestAnswers.Valid(Persona), Now);

        var raised = Assert.Single(assessment.DomainEvents);
        Assert.Equal(new AssessmentCompleted(assessment.Id, Owner), raised);
    }

    [Fact]
    public void Complete_TwoAssessments_GetDifferentIds()
    {
        var answers = TestAnswers.Valid(Persona);

        Assert.NotEqual(
            Assessment.Complete(Owner, SuitabilityPolicies.V1, answers, Now).Id,
            Assessment.Complete(Owner, SuitabilityPolicies.V1, answers, Now).Id);
    }
}
