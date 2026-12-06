namespace VestAlign.Domain.Suitability;

/// <summary>
/// The risk profile computed from one answer set (baseline 3.2 step 6). Codes and numbers only: the UI renders them.
/// Two results are equal when every value, list included, is equal.
/// </summary>
public sealed record SuitabilityResult(
    int PolicyVersion,
    RiskScore CapacityScore,
    ProfileLevel CapacityLevel,
    RiskScore ToleranceScore,
    ProfileLevel ToleranceLevel,
    IReadOnlyList<string> AppliedCaps,
    ProfileLevel CappedCapacityLevel,
    ProfileLevel Profile,
    BindingAxis BindingAxis,
    IReadOnlyList<string> Notices,
    HorizonBand HorizonBand,
    ProfileParameters Parameters)
{
    public bool Equals(SuitabilityResult? other) =>
        other is not null
        && PolicyVersion == other.PolicyVersion
        && CapacityScore == other.CapacityScore
        && CapacityLevel == other.CapacityLevel
        && ToleranceScore == other.ToleranceScore
        && ToleranceLevel == other.ToleranceLevel
        && AppliedCaps.SequenceEqual(other.AppliedCaps)
        && CappedCapacityLevel == other.CappedCapacityLevel
        && Profile == other.Profile
        && BindingAxis == other.BindingAxis
        && Notices.SequenceEqual(other.Notices)
        && HorizonBand == other.HorizonBand
        && Parameters == other.Parameters;

    public override int GetHashCode() =>
        HashCode.Combine(PolicyVersion, CapacityScore, ToleranceScore, CappedCapacityLevel, Profile, BindingAxis, HorizonBand);
}
