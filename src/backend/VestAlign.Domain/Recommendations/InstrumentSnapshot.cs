using VestAlign.Domain.Catalog;

namespace VestAlign.Domain.Recommendations;

/// <summary>
/// The instrument attributes a recommendation evaluates and copies, so the snapshot reads the same after the catalog
/// changes. <see cref="MinimumHorizonYears"/> is the evaluated catalog policy's value (null for target-date funds);
/// <see cref="ProspectusDocumentId"/> is the current prospectus document at creation, if any (citations, #15).
/// </summary>
public sealed record InstrumentSnapshot(
    string Ticker,
    string Name,
    Vehicle Vehicle,
    AssetClass AssetClass,
    string VanguardCategory,
    int RiskLevel,
    decimal ExpenseRatioPercent,
    DateOnly ExpenseRatioAsOf,
    HorizonClass HorizonClass,
    int? MinimumHorizonYears,
    decimal? EquitySharePercent,
    int? TargetYear,
    Guid? ProspectusDocumentId);
