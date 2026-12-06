using VestAlign.Domain.Assessments;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Assessments;

/// <summary>A completed assessment: codes and numbers only (the SPA renders the wording) and the disclaimer.</summary>
public sealed record AssessmentResponse(
    Guid Id,
    DateTimeOffset CompletedAt,
    int PolicyVersion,
    ProfileLevel Profile,
    AxisResult Capacity,
    AxisResult Tolerance,
    ProfileLevel CappedCapacityLevel,
    IReadOnlyList<string> AppliedCaps,
    BindingAxis BindingAxis,
    IReadOnlyList<string> Notices,
    HorizonBand HorizonBand,
    ProfileParametersResponse Parameters,
    IReadOnlyList<AnswerSnapshot> Answers,
    string Disclaimer)
{
    public static AssessmentResponse From(Assessment assessment)
    {
        ArgumentNullException.ThrowIfNull(assessment);
        var profile = assessment.Profile;
        var details = profile.Details;
        return new AssessmentResponse(
            assessment.Id.Value,
            assessment.CompletedAt,
            assessment.PolicyVersion,
            profile.Profile,
            new AxisResult(profile.CapacityScore, details.CapacityLevel),
            new AxisResult(profile.ToleranceScore, details.ToleranceLevel),
            details.CappedCapacityLevel,
            details.AppliedCaps,
            profile.BindingAxis,
            details.Notices,
            profile.HorizonBand,
            new ProfileParametersResponse(details.MaxInstrumentRisk, details.TargetEquityShare),
            assessment.Answers,
            Domain.Common.Disclaimer.Text);
    }
}

public sealed record AxisResult(int Score, ProfileLevel Level);

public sealed record ProfileParametersResponse(int MaxInstrumentRisk, decimal TargetEquityShare);

/// <summary>One history row.</summary>
public sealed record AssessmentSummary(Guid Id, DateTimeOffset CompletedAt, ProfileLevel Profile, int PolicyVersion);
