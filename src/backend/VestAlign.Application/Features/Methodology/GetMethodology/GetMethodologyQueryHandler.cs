using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Questionnaire;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Methodology.GetMethodology;

public sealed class GetMethodologyQueryHandler : IQueryHandler<GetMethodologyQuery, Result<MethodologyResponse>>
{
    // Policy and wording are fixed in code, so the response is built once.
    private static readonly MethodologyResponse Current = Build(SuitabilityPolicies.Current, QuestionnaireText.V1);

    public Task<Result<MethodologyResponse>> Handle(GetMethodologyQuery query, CancellationToken cancellationToken) =>
        Task.FromResult<Result<MethodologyResponse>>(Current);

    private static MethodologyResponse Build(SuitabilityPolicy policy, QuestionnaireWording wording) =>
        new(
            policy.Version,
            new MethodologyScoring(
                SuitabilityPolicy.AxisMaximumPoints,
                RiskScore.Max / SuitabilityPolicy.AxisMaximumPoints,
                RiskScore.Max,
                SuitabilityScorer.NoticeLevelGap),
            [
                .. Enum.GetValues<Axis>().Select(axis => new MethodologySection(
                    axis,
                    wording.SectionTitles[axis],
                    [
                        .. policy.Questions.Where(q => q.Axis == axis).Select(q =>
                        {
                            var text = wording.Questions[q.Code.Value];
                            return new MethodologyQuestion(
                                q.Code.Value,
                                text.Text,
                                [.. q.Options.Select(o => new MethodologyOption(o.Code.Value, text.Options[o.Code.Value], o.Points))]);
                        }),
                    ])),
            ],
            [.. policy.LevelBands.Select(b => new MethodologyLevelBand(b.MinScore, b.MaxScore, b.Level))],
            [.. policy.Caps.Select(c => new MethodologyCap(c.ReasonCode, c.Question.Value, c.Option.Value, c.MaximumLevel))],
            [.. policy.Parameters.Select(p => new MethodologyParameters(p.Level, p.MaxInstrumentRisk.Value, p.TargetEquityShare.Percent))],
            Disclaimer.Text);
}
