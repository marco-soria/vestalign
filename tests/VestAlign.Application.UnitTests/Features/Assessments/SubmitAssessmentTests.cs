using Microsoft.Extensions.Time.Testing;
using VestAlign.Application.Features.Assessments;
using VestAlign.Application.Features.Assessments.SubmitAssessment;
using VestAlign.Application.UnitTests.Features.Users;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.Users;

namespace VestAlign.Application.UnitTests.Features.Assessments;

public sealed class SubmitAssessmentTests
{
    private const string Persona = "Y6_10 M3_6 P25_50 VARIABLE NO HOLD GROWTH_AND_INCOME C NO_SUCH_FALL NONE";
    private static readonly ExternalIdentity Identity = ExternalIdentity.Create("https://issuer/v2.0", "subject-1").Value;
    private static readonly SubmitAssessmentCommandValidator Validator = new();

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public void Validate_CompleteAnswers_ReturnsNoErrors()
    {
        Assert.Empty(Validator.Validate(Command(Answers())));
    }

    [Fact]
    public void Validate_QuestionAnsweredTwice_ReturnsDuplicateOnce()
    {
        var answers = Answers().Append(new SubmittedAnswer("T3_RANGE_CHOICE", "A")).Append(new SubmittedAnswer("T3_RANGE_CHOICE", "B"));

        var error = Assert.Single(Validator.Validate(Command(answers)));

        Assert.Equal(("answers.T3_RANGE_CHOICE", "Answers.Duplicate"), (error.Field, error.Code));
    }

    [Fact]
    public void Validate_QuestionLeftOut_ReturnsMissing()
    {
        var error = Assert.Single(Validator.Validate(Command(Answers().Where(a => a.QuestionCode != "C2_EMERGENCY_FUND"))));

        Assert.Equal(("answers.C2_EMERGENCY_FUND", AnswerSet.MissingCode), (error.Field, error.Code));
    }

    [Fact]
    public void Validate_NoAnswersAtAll_ReturnsMissingForEveryQuestion()
    {
        var errors = Validator.Validate(new SubmitAssessmentCommand(1, null));

        Assert.Equal(10, errors.Count(e => e.Code == AnswerSet.MissingCode));
    }

    [Theory]
    [InlineData("X9_EXTRA", "answers.X9_EXTRA")]
    [InlineData("lower case", "answers[10].questionCode")]
    [InlineData(null, "answers[10].questionCode")]
    public void Validate_UnknownQuestion_ReturnsUnknownQuestion(string? question, string field)
    {
        var error = Assert.Single(Validator.Validate(Command(Answers().Append(new SubmittedAnswer(question, "A")))));

        Assert.Equal((field, AnswerSet.UnknownQuestionCode), (error.Field, error.Code));
    }

    [Theory]
    [InlineData("Z")]
    [InlineData("not-a-code")]
    [InlineData(null)]
    public void Validate_UnknownOption_ReturnsUnknownOptionOnly(string? option)
    {
        var answers = Answers().Select(a => a.QuestionCode == "T3_RANGE_CHOICE" ? a with { OptionCode = option } : a);

        var error = Assert.Single(Validator.Validate(Command(answers)));

        Assert.Equal(("answers.T3_RANGE_CHOICE", AnswerSet.UnknownOptionCode), (error.Field, error.Code));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Validate_OtherPolicyVersion_ReturnsNoErrorsSoTheHandlerAnswers409(int version)
    {
        Assert.Empty(Validator.Validate(new SubmitAssessmentCommand(version, [new SubmittedAnswer("bad", null)])));
    }

    [Fact]
    public async Task Handle_OtherPolicyVersion_ReturnsPolicyOutdated()
    {
        var (handler, repository) = Handler(UserId.New());

        var result = await handler.Handle(new SubmitAssessmentCommand(2, [.. Answers()]), _ct);

        Assert.Equal(Assessment.PolicyOutdated, result.Error);
        Assert.Empty(repository.Added);
    }

    [Fact]
    public async Task Handle_NotProvisioned_ReturnsForbiddenNotProvisioned()
    {
        var (handler, repository) = Handler(null);

        var result = await handler.Handle(Command(Answers()), _ct);

        Assert.Equal(("User.NotProvisioned", ErrorType.Forbidden), (result.Error!.Code, result.Error.Type));
        Assert.Empty(repository.Added);
    }

    [Fact]
    public async Task Handle_ValidAnswers_AddsTheAssessmentAndReturnsItsProfile()
    {
        var owner = UserId.New();
        var (handler, repository) = Handler(owner);

        var result = await handler.Handle(Command(Answers()), _ct);

        var added = Assert.Single(repository.Added);
        Assert.Equal(owner, added.OwnerId);
        Assert.Equal(added.Id.Value, result.Value.Id);
        Assert.Equal((ProfileLevel.Balanced, 70, 50), (result.Value.Profile, result.Value.Capacity.Score, result.Value.Tolerance.Score));
        Assert.Equal(Disclaimer.Text, result.Value.Disclaimer);
    }

    [Fact]
    public async Task Handle_SubMicrosecondClock_StoresCompletedAtAtMicrosecondPrecision()
    {
        var repository = new FakeAssessmentRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero).AddTicks(1_234_567));
        var handler = new SubmitAssessmentCommandHandler(new FakeCurrentUser(Identity, userId: UserId.New()), repository, time);

        var result = await handler.Handle(Command(Answers()), _ct);

        Assert.Equal(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero).AddTicks(1_234_560), result.Value.CompletedAt);
        Assert.Equal(result.Value.CompletedAt, Assert.Single(repository.Added).CompletedAt);
    }

    private static IEnumerable<SubmittedAnswer> Answers() =>
        SuitabilityPolicies.V1.Questions.Zip(Persona.Split(' '), (q, o) => new SubmittedAnswer(q.Code.Value, o));

    private static SubmitAssessmentCommand Command(IEnumerable<SubmittedAnswer> answers) => new(1, [.. answers]);

    private static (SubmitAssessmentCommandHandler Handler, FakeAssessmentRepository Repository) Handler(UserId? userId)
    {
        var repository = new FakeAssessmentRepository();
        var handler = new SubmitAssessmentCommandHandler(new FakeCurrentUser(Identity, userId: userId), repository, new FakeTimeProvider());
        return (handler, repository);
    }
}
