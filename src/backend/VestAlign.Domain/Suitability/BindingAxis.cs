namespace VestAlign.Domain.Suitability;

/// <summary>Which axis decided the final profile: the lower one, or both when the capped capacity equals tolerance.</summary>
public enum BindingAxis
{
    Capacity,
    Tolerance,
    Both,
}
