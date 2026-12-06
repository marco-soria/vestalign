namespace VestAlign.Application.Features.Catalog.ImportCatalog;

/// <summary>
/// A dated instrument manifest (<c>samples/instruments/</c>) as its JSON reads, before validation. Enum fields stay
/// strings so the importer reports an unknown value as a field error.
/// </summary>
public sealed record CatalogManifest(DateOnly SnapshotDate, string Source, IReadOnlyList<ManifestInstrument> Instruments);

/// <summary>One manifest entry; field meanings in <c>samples/instruments/README.md</c>.</summary>
public sealed record ManifestInstrument(
    string Ticker,
    string VanguardFundId,
    string Name,
    string Vehicle,
    string AssetClass,
    string VanguardStyle,
    string VanguardType,
    string VanguardCategory,
    string ManagementStyle,
    decimal ExpenseRatioPercent,
    DateOnly ExpenseRatioAsOf,
    int VanguardRiskLevel,
    int MinimumInitialInvestmentUsd,
    DateOnly InceptionDate,
    string HorizonClass,
    decimal? EquitySharePercent,
    int? TargetYear,
    string ProfileUrl,
    string LiteratureUrl,
    string SummaryProspectusUrl);
