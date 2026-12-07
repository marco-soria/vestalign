using System.Text.Json;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Recommendations;

namespace VestAlign.Domain.UnitTests.Recommendations;

internal static class TestSnapshots
{
    /// <summary>A synthetic instrument; each test sets the fields it is about.</summary>
    public static InstrumentSnapshot Create(
        string ticker,
        HorizonClass horizonClass = HorizonClass.BroadEquity,
        int risk = 4,
        decimal expenseRatio = 0.03m,
        string? category = null,
        decimal? equityShare = null,
        int? targetYear = null,
        Guid? prospectus = null) =>
        new(ticker, ticker + " Fund", Vehicle.Etf, AssetClass.Equity, category ?? ticker + " Category", risk, expenseRatio,
            new DateOnly(2025, 12, 19), horizonClass, CatalogPolicies.V1.MinimumHorizonYears(horizonClass), equityShare, targetYear, prospectus);

    /// <summary>Every instrument of the shipped 2026-12-05 seed (all active).</summary>
    public static IReadOnlyList<InstrumentSnapshot> Seed { get; } = LoadSeed();

    public static InstrumentSnapshot SeedTicker(string ticker) => Seed.Single(i => i.Ticker == ticker);

    private static List<InstrumentSnapshot> LoadSeed()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Recommendations", "vanguard-sample-2026-12-05.json"));
        using var document = JsonDocument.Parse(stream);
        return [.. document.RootElement.GetProperty("instruments").EnumerateArray().Select(i =>
        {
            var horizonClass = Enum.Parse<HorizonClass>(i.GetProperty("horizonClass").GetString()!);
            return new InstrumentSnapshot(
                i.GetProperty("ticker").GetString()!,
                i.GetProperty("name").GetString()!,
                i.GetProperty("vehicle").GetString() == "ETF" ? Vehicle.Etf : Vehicle.MutualFund,
                Enum.Parse<AssetClass>(i.GetProperty("assetClass").GetString()!),
                i.GetProperty("vanguardCategory").GetString()!,
                i.GetProperty("vanguardRiskLevel").GetInt32(),
                i.GetProperty("expenseRatioPercent").GetDecimal(),
                DateOnly.Parse(i.GetProperty("expenseRatioAsOf").GetString()!, System.Globalization.CultureInfo.InvariantCulture),
                horizonClass,
                CatalogPolicies.V1.MinimumHorizonYears(horizonClass),
                i.GetProperty("equitySharePercent").ValueKind == JsonValueKind.Null ? null : i.GetProperty("equitySharePercent").GetDecimal(),
                i.GetProperty("targetYear").ValueKind == JsonValueKind.Null ? null : i.GetProperty("targetYear").GetInt32(),
                null);
        })];
    }
}
