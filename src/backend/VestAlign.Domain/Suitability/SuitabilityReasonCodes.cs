namespace VestAlign.Domain.Suitability;

/// <summary>Reason codes of capacity caps; the UI renders them (suitability-domain rules).</summary>
public static class CapReasonCodes
{
    public const string HorizonUnderOneYear = "Cap.HorizonUnderOneYear";
    public const string HorizonUnderThreeYears = "Cap.HorizonUnderThreeYears";
    public const string HorizonUnderSixYears = "Cap.HorizonUnderSixYears";
    public const string NoEmergencyFund = "Cap.NoEmergencyFund";
    public const string HighLiquidityNeed = "Cap.HighLiquidityNeed";
}

/// <summary>Reason codes of notices: educational, no effect on the profile.</summary>
public static class NoticeCodes
{
    public const string ToleranceExceedsCapacity = "Notice.ToleranceExceedsCapacity";
}
