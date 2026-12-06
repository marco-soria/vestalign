using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Questionnaire.GetQuestionnaire;

public sealed record GetQuestionnaireQuery : IQuery<Result<QuestionnaireResponse>>;
