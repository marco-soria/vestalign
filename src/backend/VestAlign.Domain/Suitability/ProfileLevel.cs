namespace VestAlign.Domain.Suitability;

/// <summary>The four risk profiles, ordered from least to most risk: compare them with <c>&lt;</c> and <c>&gt;</c>.</summary>
public enum ProfileLevel
{
    Conservative = 1,
    Moderate = 2,
    Balanced = 3,
    AggressiveGrowth = 4,
}
