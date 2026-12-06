using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Assessments.SubmitAssessment;

/// <summary>
/// One answer per question (<c>Answers.Duplicate</c>, VA-D-116), then the <see cref="AnswerSet"/> checks against the
/// current policy. A request for another policy version passes untouched: the handler answers it with 409, so an
/// outdated client is told to reload rather than shown answer errors. Field names never echo a malformed code.
/// </summary>
public sealed class SubmitAssessmentCommandValidator : IValidator<SubmitAssessmentCommand>
{
    public const string DuplicateCode = "Answers.Duplicate";

    public IReadOnlyList<FieldError> Validate(SubmitAssessmentCommand request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var policy = SuitabilityPolicies.Current;
        if (request.PolicyVersion != policy.Version)
        {
            return [];
        }

        var errors = new List<FieldError>();
        var answers = new Dictionary<QuestionCode, OptionCode>();
        var answered = new HashSet<QuestionCode>();
        var duplicates = new HashSet<QuestionCode>();
        foreach (var (answer, index) in (request.Answers ?? []).Select((answer, index) => (answer, index)))
        {
            if (QuestionCode.Create(answer?.QuestionCode) is not { IsSuccess: true } question)
            {
                errors.Add(new FieldError(
                    $"answers[{index}].questionCode", AnswerSet.UnknownQuestionCode, "The question is not part of this questionnaire."));
                continue;
            }

            if (!answered.Add(question.Value))
            {
                if (duplicates.Add(question.Value))
                {
                    errors.Add(new FieldError(
                        $"answers.{question.Value.Value}", DuplicateCode, "Every question must be answered only once."));
                }

                continue;
            }

            if (OptionCode.Create(answer!.OptionCode) is { IsSuccess: true } option)
            {
                answers.Add(question.Value, option.Value);
            }
            else if (policy.FindQuestion(question.Value) is not null)
            {
                errors.Add(new FieldError(
                    $"answers.{question.Value.Value}", AnswerSet.UnknownOptionCode, "The option is not one of this question's options."));
            }
            else
            {
                errors.Add(new FieldError(
                    $"answers.{question.Value.Value}", AnswerSet.UnknownQuestionCode, "The question is not part of this questionnaire."));
            }
        }

        if (AnswerSet.Create(policy, answers) is { Error: ValidationError answerErrors })
        {
            // A question answered with a malformed option is already reported; it is not also missing.
            errors.AddRange(answerErrors.Errors.Where(e =>
                e.Code != AnswerSet.MissingCode || !answered.Any(q => e.Field == $"answers.{q.Value}")));
        }

        return errors;
    }
}
