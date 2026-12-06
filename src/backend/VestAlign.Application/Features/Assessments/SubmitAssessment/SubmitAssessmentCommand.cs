using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Assessments.SubmitAssessment;

/// <summary>All answers to the questionnaire of <paramref name="PolicyVersion"/>, in one request. No drafts, no edits.</summary>
public sealed record SubmitAssessmentCommand(int PolicyVersion, IReadOnlyList<SubmittedAnswer>? Answers)
    : ICommand<Result<AssessmentResponse>>;

public sealed record SubmittedAnswer(string? QuestionCode, string? OptionCode);
