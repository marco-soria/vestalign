using VestAlign.Domain.Suitability;

namespace VestAlign.Domain.UnitTests.Suitability;

/// <summary>Builds answers to policy v1 from option codes in question order, as the Brief #8 persona table writes them.</summary>
internal static class TestAnswers
{
    /// <summary>"LT1 NONE GT75 NONE_OR_UNCERTAIN MORE_THAN_HALF / SELL_ALL PRESERVE A NEVER_INVESTED NONE".</summary>
    public static Dictionary<QuestionCode, OptionCode> Parse(string options)
    {
        var codes = options.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(c => c != "/").ToArray();
        var questions = SuitabilityPolicies.V1.Questions;
        if (codes.Length != questions.Count)
        {
            throw new ArgumentException($"Expected {questions.Count} option codes, got {codes.Length}.", nameof(options));
        }

        return questions.Zip(codes).ToDictionary(p => p.First.Code, p => OptionCode.Create(p.Second).Value);
    }

    public static AnswerSet Valid(string options) => AnswerSet.Create(SuitabilityPolicies.V1, Parse(options)).Value;

    public static SuitabilityResult Evaluate(string options) =>
        SuitabilityScorer.Evaluate(SuitabilityPolicies.V1, Valid(options));

    public static QuestionCode Question(string code) => QuestionCode.Create(code).Value;

    public static OptionCode Option(string code) => OptionCode.Create(code).Value;
}
