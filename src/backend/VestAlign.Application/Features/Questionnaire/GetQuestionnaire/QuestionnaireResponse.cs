using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Questionnaire.GetQuestionnaire;

/// <summary>The current questionnaire: codes and wording, never points (the rules are on the methodology page).</summary>
public sealed record QuestionnaireResponse(int PolicyVersion, IReadOnlyList<QuestionnaireSection> Sections);

public sealed record QuestionnaireSection(Axis Axis, string Title, IReadOnlyList<QuestionnaireQuestion> Questions);

public sealed record QuestionnaireQuestion(string Code, string Text, IReadOnlyList<QuestionnaireOption> Options);

public sealed record QuestionnaireOption(string Code, string Label);
