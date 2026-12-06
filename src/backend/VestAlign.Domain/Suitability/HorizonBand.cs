using System.Diagnostics.CodeAnalysis;

namespace VestAlign.Domain.Suitability;

/// <summary>
/// The investment horizon as answered to <c>C1_HORIZON</c>; member names are that question's option codes. Eligibility
/// (Phase 3) compares an instrument's minimum horizon with <c>LowerBoundYears</c>.
/// </summary>
[SuppressMessage("Naming", "CA1707", Justification = "Members mirror the C1_HORIZON option codes of the policy.")]
public enum HorizonBand
{
    LT1,
    Y1_2,
    Y3_5,
    Y6_10,
    Y11_20,
    GT20,
}

public static class HorizonBandExtensions
{
    extension(HorizonBand band)
    {
        /// <summary>The shortest horizon in the band, in whole years.</summary>
        public int LowerBoundYears => band switch
        {
            HorizonBand.LT1 => 0,
            HorizonBand.Y1_2 => 1,
            HorizonBand.Y3_5 => 3,
            HorizonBand.Y6_10 => 6,
            HorizonBand.Y11_20 => 11,
            HorizonBand.GT20 => 21,
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, null),
        };

        /// <summary>The longest horizon in the band, in whole years; <c>null</c> for the open-ended band.</summary>
        public int? UpperBoundYears => band switch
        {
            HorizonBand.LT1 => 0,
            HorizonBand.Y1_2 => 2,
            HorizonBand.Y3_5 => 5,
            HorizonBand.Y6_10 => 10,
            HorizonBand.Y11_20 => 20,
            HorizonBand.GT20 => null,
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, null),
        };
    }
}
