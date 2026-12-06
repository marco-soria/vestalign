using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Domain.UnitTests.Catalog;

/// <summary>VBIAX as the 2026-12-05 manifest lists it; each test changes the field it is about.</summary>
internal static class TestInstruments
{
    public static Result<InstrumentAttributes> Vbiax(
        string fundId = "0002",
        string name = "Vanguard Balanced Index Fund Admiral Shares",
        decimal expenseRatio = 0.07m,
        int riskLevel = 3,
        int minimum = 3000,
        HorizonClass horizonClass = HorizonClass.ModerateAllocation,
        decimal? equityShare = 60m,
        int? targetYear = null,
        string profileUrl = "https://investor.vanguard.com/investment-products/mutual-funds/profile/vbiax",
        string literatureUrl = "https://personal1.vanguard.com/usa/ngf-next-gen-form-webapp/public/fund-literatures/0002",
        string prospectusUrl = "https://personal1.vanguard.com/pub/Pdf/sp2.pdf") =>
        InstrumentAttributes.Create(
            fundId, name, Vehicle.MutualFund, AssetClass.MultiAsset, "Balanced", "Balanced", "Moderate Allocation",
            ManagementStyle.Index, expenseRatio, new DateOnly(2025, 4, 29), riskLevel, minimum, new DateOnly(2000, 11, 13),
            horizonClass, equityShare, targetYear, profileUrl, literatureUrl, prospectusUrl);
}
