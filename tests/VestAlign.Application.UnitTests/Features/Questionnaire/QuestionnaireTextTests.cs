using VestAlign.Application.Features.Questionnaire;
using VestAlign.Application.Features.Questionnaire.GetQuestionnaire;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.UnitTests.Features.Questionnaire;

public sealed class QuestionnaireTextTests
{
    private static readonly SuitabilityPolicy Policy = SuitabilityPolicies.V1;
    private static readonly QuestionnaireWording Wording = QuestionnaireText.V1;

    [Fact]
    public void V1_QuestionCodes_MatchThePolicyExactly()
    {
        Assert.Equal(1, Wording.PolicyVersion);
        Assert.Equal(
            Policy.Questions.Select(q => q.Code.Value).Order(StringComparer.Ordinal),
            Wording.Questions.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void V1_OptionCodes_MatchThePolicyExactlyPerQuestion()
    {
        Assert.All(Policy.Questions, question => Assert.Equal(
            question.Options.Select(o => o.Code.Value).Order(StringComparer.Ordinal),
            Wording.Questions[question.Code.Value].Options.Keys.Order(StringComparer.Ordinal)));
    }

    [Fact]
    public void V1_EveryTextAndTitle_IsNotBlank()
    {
        Assert.Equal(Enum.GetValues<Axis>(), Wording.SectionTitles.Keys.Order());
        Assert.All(Wording.SectionTitles.Values, title => Assert.False(string.IsNullOrWhiteSpace(title)));
        Assert.All(Wording.Questions.Values, q =>
        {
            Assert.False(string.IsNullOrWhiteSpace(q.Text));
            Assert.All(q.Options.Values, label => Assert.False(string.IsNullOrWhiteSpace(label)));
        });
    }

    [Fact]
    public async Task Handle_Always_ReturnsTheCurrentPolicyInSectionAndQuestionOrder()
    {
        var response = (await new GetQuestionnaireQueryHandler().Handle(
            new GetQuestionnaireQuery(), TestContext.Current.CancellationToken)).Value;

        Assert.Equal(1, response.PolicyVersion);
        Assert.Equal(
            [(Axis.Capacity, "Your financial situation"), (Axis.Tolerance, "Your attitude to risk")],
            response.Sections.Select(s => (s.Axis, s.Title)));
        Assert.Equal(
            Policy.Questions.Select(q => q.Code.Value),
            response.Sections.SelectMany(s => s.Questions).Select(q => q.Code));
        var horizon = response.Sections[0].Questions[0];
        Assert.Equal("When do you expect to withdraw most of this money?", horizon.Text);
        Assert.Equal(new QuestionnaireOption("LT1", "In less than 1 year"), horizon.Options[0]);
    }
}
