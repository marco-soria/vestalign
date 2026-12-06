namespace VestAlign.Domain.Assessments;

/// <summary>One stored answer: the question and option codes as submitted and validated.</summary>
public sealed record AnswerSnapshot(string QuestionCode, string OptionCode);
