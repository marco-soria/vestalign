using System.Collections.Frozen;

namespace VestAlign.Domain.Catalog;

/// <summary>
/// A versioned mapping of every <see cref="HorizonClass"/> to its minimum horizon in years. A null minimum means the
/// class has its own rule (<see cref="HorizonClass.TargetDate"/>: the target-year window, Phase 3).
/// </summary>
public sealed class CatalogPolicy
{
    private readonly FrozenDictionary<HorizonClass, int?> _minimumHorizonYears;

    public CatalogPolicy(int version, IReadOnlyDictionary<HorizonClass, int?> minimumHorizonYears)
    {
        ArgumentNullException.ThrowIfNull(minimumHorizonYears);
        // A policy that misses a class is a programming fault, not an expected failure.
        if (Enum.GetValues<HorizonClass>().Any(horizonClass => !minimumHorizonYears.ContainsKey(horizonClass)))
        {
            throw new ArgumentException("Every horizon class needs a minimum horizon.", nameof(minimumHorizonYears));
        }

        Version = version;
        _minimumHorizonYears = minimumHorizonYears.ToFrozenDictionary();
    }

    public int Version { get; }

    public int? MinimumHorizonYears(HorizonClass horizonClass) => _minimumHorizonYears[horizonClass];
}

/// <summary>Every catalog policy ever published. Add a version next to the others; never edit one.</summary>
public static class CatalogPolicies
{
    /// <summary>Baseline section 4.</summary>
    public static CatalogPolicy V1 { get; } = new(1, new Dictionary<HorizonClass, int?>
    {
        [HorizonClass.Cash] = 0,
        [HorizonClass.ShortTermBond] = 1,
        [HorizonClass.CoreBond] = 3,
        [HorizonClass.ConservativeAllocation] = 3,
        [HorizonClass.LongTermBond] = 5,
        [HorizonClass.ModerateAllocation] = 5,
        [HorizonClass.BroadEquity] = 5,
        [HorizonClass.TargetDate] = null,
        [HorizonClass.ConcentratedEquity] = 7,
    });

    public static CatalogPolicy Current => V1;
}
