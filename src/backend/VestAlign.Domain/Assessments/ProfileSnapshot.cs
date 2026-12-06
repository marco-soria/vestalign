using VestAlign.Domain.Suitability;

namespace VestAlign.Domain.Assessments;

/// <summary>
/// Every field of the <see cref="SuitabilityResult"/> an assessment was scored with, frozen at completion. The fields
/// that are queried sit at the top; the rest are <see cref="ProfileDetails"/>.
/// </summary>
public sealed record ProfileSnapshot(
    ProfileLevel Profile,
    int CapacityScore,
    int ToleranceScore,
    BindingAxis BindingAxis,
    HorizonBand HorizonBand,
    ProfileDetails Details)
{
    public static ProfileSnapshot From(SuitabilityResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new ProfileSnapshot(
            result.Profile,
            result.CapacityScore.Value,
            result.ToleranceScore.Value,
            result.BindingAxis,
            result.HorizonBand,
            new ProfileDetails(
                result.CapacityLevel,
                result.ToleranceLevel,
                result.CappedCapacityLevel,
                [.. result.AppliedCaps],
                [.. result.Notices],
                result.Parameters.MaxInstrumentRisk.Value,
                result.Parameters.TargetEquityShare.Percent));
    }
}

/// <summary>Levels, applied cap and notice codes, and the profile parameters of a <see cref="ProfileSnapshot"/>.</summary>
public sealed record ProfileDetails(
    ProfileLevel CapacityLevel,
    ProfileLevel ToleranceLevel,
    ProfileLevel CappedCapacityLevel,
    IReadOnlyList<string> AppliedCaps,
    IReadOnlyList<string> Notices,
    int MaxInstrumentRisk,
    decimal TargetEquityShare);
