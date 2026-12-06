namespace VestAlign.Domain.Catalog;

/// <summary>How the fund is held. The manifest writes <c>ETF</c>; the Api returns the enum name.</summary>
public enum Vehicle
{
    Etf,
    MutualFund,
}

/// <summary>Derived from the Vanguard style (samples/instruments/README.md).</summary>
public enum AssetClass
{
    Cash,
    FixedIncome,
    MultiAsset,
    Equity,
}

public enum ManagementStyle
{
    Index,
    Active,
}

/// <summary>The VestAlign classification the catalog policy maps to a minimum horizon (baseline section 4).</summary>
public enum HorizonClass
{
    Cash,
    ShortTermBond,
    CoreBond,
    ConservativeAllocation,
    LongTermBond,
    ModerateAllocation,
    BroadEquity,
    TargetDate,
    ConcentratedEquity,
}
