using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Questionnaire.GetQuestionnaire;

public sealed class GetQuestionnaireQueryHandler : IQueryHandler<GetQuestionnaireQuery, Result<QuestionnaireResponse>>
{
    // Policy and wording are fixed in code, so the response is built once.
    private static readonly QuestionnaireResponse Current = Build(SuitabilityPolicies.Current, QuestionnaireText.V1);

    public Task<Result<QuestionnaireResponse>> Handle(GetQuestionnaireQuery query, CancellationToken cancellationToken) =>
        Task.FromResult<Result<QuestionnaireResponse>>(Current);

    private static QuestionnaireResponse Build(SuitabilityPolicy policy, QuestionnaireWording wording) =>
        new(
            policy.Version,
            [
                .. Enum.GetValues<Axis>().Select(axis => new QuestionnaireSection(
                    axis,
                    wording.SectionTitles[axis],
                    [
                        .. policy.Questions.Where(q => q.Axis == axis).Select(q =>
                        {
                            var text = wording.Questions[q.Code.Value];
                            return new QuestionnaireQuestion(
                                q.Code.Value,
                                text.Text,
                                [.. q.Options.Select(o => new QuestionnaireOption(o.Code.Value, text.Options[o.Code.Value]))]);
                        }),
                    ])),
            ]);
}
