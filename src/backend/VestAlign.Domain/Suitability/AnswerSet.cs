using VestAlign.Domain.Common;

namespace VestAlign.Domain.Suitability;

/// <summary>A complete, valid set of answers to one policy: every question answered once with one of its options.</summary>
public sealed class AnswerSet
{
    public const string MissingCode = "Answers.Missing";
    public const string UnknownQuestionCode = "Answers.UnknownQuestion";
    public const string UnknownOptionCode = "Answers.UnknownOption";

    private readonly Dictionary<QuestionCode, OptionCode> _answers;

    private AnswerSet(int policyVersion, Dictionary<QuestionCode, OptionCode> answers)
    {
        PolicyVersion = policyVersion;
        _answers = answers;
    }

    public int PolicyVersion { get; }

    /// <summary>The answers in the policy's question order.</summary>
    public IReadOnlyDictionary<QuestionCode, OptionCode> Answers => _answers.AsReadOnly();

    public OptionCode this[QuestionCode question] => _answers[question];

    /// <summary>
    /// Validates <paramref name="answers"/> against <paramref name="policy"/>. All failures come back as one
    /// <see cref="ValidationError"/> whose fields are <c>answers.&lt;question code&gt;</c>. A dictionary cannot hold a
    /// question twice; duplicates in a request are rejected by the API's request validation (VA-D-116).
    /// </summary>
    public static Result<AnswerSet> Create(SuitabilityPolicy policy, IReadOnlyDictionary<QuestionCode, OptionCode> answers)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(answers);

        var errors = new List<FieldError>();
        var valid = new Dictionary<QuestionCode, OptionCode>();
        foreach (var question in policy.Questions)
        {
            var field = Field(question.Code);
            if (!answers.TryGetValue(question.Code, out OptionCode? option) || option is null)
            {
                errors.Add(new FieldError(field, MissingCode, "Every question must be answered."));
            }
            else if (question.Options.All(o => o.Code != option))
            {
                errors.Add(new FieldError(field, UnknownOptionCode, "The option is not one of this question's options."));
            }
            else
            {
                valid.Add(question.Code, option);
            }
        }

        foreach (var unknown in answers.Keys.Where(q => policy.FindQuestion(q) is null).OrderBy(q => q.Value, StringComparer.Ordinal))
        {
            errors.Add(new FieldError(Field(unknown), UnknownQuestionCode, "The question is not part of this questionnaire."));
        }

        return errors.Count > 0 ? new ValidationError(errors) : new AnswerSet(policy.Version, valid);
    }

    private static string Field(QuestionCode question) => $"answers.{question.Value}";
}
