using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;
using static VestAlign.Domain.UnitTests.Suitability.TestAnswers;

namespace VestAlign.Domain.UnitTests.Suitability;

public sealed class AnswerSetTests
{
    private const string Complete = "GT20 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED";

    [Fact]
    public void Create_CompleteAnswers_KeepsThemInPolicyOrder()
    {
        var answers = AnswerSet.Create(SuitabilityPolicies.V1, Parse(Complete).Reverse().ToDictionary()).Value;

        Assert.Equal(1, answers.PolicyVersion);
        Assert.Equal(SuitabilityPolicies.V1.Questions.Select(q => q.Code), answers.Answers.Keys);
        Assert.Equal(Option("GT20"), answers[Question("C1_HORIZON")]);
    }

    [Fact]
    public void Create_MissingAnswer_FailsWithMissing()
    {
        var input = Parse(Complete);
        input.Remove(Question("T3_RANGE_CHOICE"));

        AssertSingleFieldError(input, "answers.T3_RANGE_CHOICE", AnswerSet.MissingCode);
    }

    [Fact]
    public void Create_NullOption_FailsWithMissing()
    {
        var input = Parse(Complete);
        input[Question("C2_EMERGENCY_FUND")] = null!;

        AssertSingleFieldError(input, "answers.C2_EMERGENCY_FUND", AnswerSet.MissingCode);
    }

    [Fact]
    public void Create_UnknownQuestion_FailsWithUnknownQuestion()
    {
        var input = Parse(Complete);
        input[Question("C6_EXTRA")] = Option("YES");

        AssertSingleFieldError(input, "answers.C6_EXTRA", AnswerSet.UnknownQuestionCode);
    }

    [Fact]
    public void Create_OptionOfAnotherQuestion_FailsWithUnknownOption()
    {
        var input = Parse(Complete);
        input[Question("C1_HORIZON")] = Option("GT6");

        AssertSingleFieldError(input, "answers.C1_HORIZON", AnswerSet.UnknownOptionCode);
    }

    [Fact]
    public void Create_SeveralProblems_ReportsAllInOneValidationError()
    {
        var input = Parse(Complete);
        input.Remove(Question("C1_HORIZON"));
        input[Question("T5_KNOWLEDGE")] = Option("EXPERT");
        input[Question("Z_EXTRA")] = Option("A");
        input[Question("A_EXTRA")] = Option("A");

        var error = Assert.IsType<ValidationError>(AnswerSet.Create(SuitabilityPolicies.V1, input).Error);

        Assert.Equal(
            [
                ("answers.C1_HORIZON", AnswerSet.MissingCode),
                ("answers.T5_KNOWLEDGE", AnswerSet.UnknownOptionCode),
                ("answers.A_EXTRA", AnswerSet.UnknownQuestionCode),
                ("answers.Z_EXTRA", AnswerSet.UnknownQuestionCode),
            ],
            error.Errors.Select(e => (e.Field, e.Code)));
    }

    [Fact]
    public void Create_Empty_ReportsEveryQuestionMissing()
    {
        var error = Assert.IsType<ValidationError>(AnswerSet.Create(SuitabilityPolicies.V1, new Dictionary<QuestionCode, OptionCode>()).Error);

        Assert.Equal(10, error.Errors.Count);
        Assert.All(error.Errors, e => Assert.Equal(AnswerSet.MissingCode, e.Code));
    }

    [Fact]
    public void Create_FieldErrorMessages_NeverContainInput()
    {
        var input = Parse(Complete);
        input[Question("T5_KNOWLEDGE")] = Option("SECRET_VALUE");

        var error = Assert.IsType<ValidationError>(AnswerSet.Create(SuitabilityPolicies.V1, input).Error);

        Assert.DoesNotContain("SECRET_VALUE", error.Errors.Single().Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_AnswersOfAnotherPolicyVersion_Throws()
    {
        var v1 = SuitabilityPolicies.V1;
        var v2 = SuitabilityPolicy.Create(2, v1.Questions, v1.LevelBands, v1.Caps, v1.Parameters).Value;

        Assert.Throws<ArgumentException>(() => SuitabilityScorer.Evaluate(v2, Valid(Complete)));
    }

    private static void AssertSingleFieldError(Dictionary<QuestionCode, OptionCode> input, string field, string code)
    {
        var error = Assert.IsType<ValidationError>(AnswerSet.Create(SuitabilityPolicies.V1, input).Error);

        Assert.Equal((field, code), (error.Errors.Single().Field, error.Errors.Single().Code));
    }
}
