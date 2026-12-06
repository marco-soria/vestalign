using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog;

public sealed record InstrumentSummary(
    string Ticker,
    string Name,
    Vehicle Vehicle,
    AssetClass AssetClass,
    string VanguardCategory,
    int RiskLevel,
    decimal ExpenseRatioPercent,
    bool IsActive);

/// <summary>
/// A page of <see cref="InstrumentSummary"/>: the <see cref="Common.Paging.PagedResponse{T}"/> fields plus the source
/// line and the disclaimer every catalog response carries.
/// </summary>
public sealed record InstrumentPage(
    IReadOnlyList<InstrumentSummary> Items,
    int Page,
    int PageSize,
    int TotalCount,
    DateOnly SnapshotDate,
    string Attribution,
    string Disclaimer);

/// <summary>
/// Every field of an instrument. <see cref="MinimumHorizonYears"/> comes from the current catalog policy (null for
/// target-date funds); <see cref="SnapshotDate"/> is the newest snapshot that listed the instrument.
/// </summary>
public sealed record InstrumentDetail(
    string Ticker,
    string VanguardFundId,
    string Name,
    Vehicle Vehicle,
    AssetClass AssetClass,
    string VanguardStyle,
    string VanguardType,
    string VanguardCategory,
    ManagementStyle ManagementStyle,
    decimal ExpenseRatioPercent,
    DateOnly ExpenseRatioAsOf,
    int RiskLevel,
    int MinimumInitialInvestmentUsd,
    DateOnly InceptionDate,
    HorizonClass HorizonClass,
    int? MinimumHorizonYears,
    decimal? EquitySharePercent,
    int? TargetYear,
    string ProfileUrl,
    string LiteratureUrl,
    string SummaryProspectusUrl,
    bool IsActive,
    DateOnly SnapshotDate,
    string Attribution,
    string Disclaimer)
{
    public static InstrumentDetail From(Instrument instrument)
    {
        ArgumentNullException.ThrowIfNull(instrument);
        var a = instrument.Attributes;
        return new InstrumentDetail(
            instrument.Ticker.Value, a.VanguardFundId, a.Name, a.Vehicle, a.AssetClass, a.VanguardStyle, a.VanguardType,
            a.VanguardCategory, a.ManagementStyle, a.ExpenseRatioPercent, a.ExpenseRatioAsOf, a.RiskLevel,
            a.MinimumInitialInvestmentUsd, a.InceptionDate, a.HorizonClass, CatalogPolicies.Current.MinimumHorizonYears(a.HorizonClass),
            a.EquitySharePercent, a.TargetYear, a.ProfileUrl, a.LiteratureUrl, a.SummaryProspectusUrl, instrument.IsActive,
            instrument.LastSnapshotDate, CatalogAttribution.For(instrument.LastSnapshotDate), Domain.Common.Disclaimer.Text);
    }
}
