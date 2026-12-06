using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Common.Paging;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog.ListInstruments;

/// <param name="AssetClass">An <see cref="Domain.Catalog.AssetClass"/> name, or null for every class.</param>
/// <param name="MaxRiskLevel">1 to 5, or null for every level.</param>
/// <param name="Active">True for active instruments (the default), false for inactive ones.</param>
public sealed record ListInstrumentsQuery(PagedRequest Paging, string? AssetClass = null, int? MaxRiskLevel = null, bool Active = true)
    : IQuery<Result<InstrumentPage>>
{
    public const string Ticker = "ticker";
    public const string ExpenseRatio = "expenseRatio";
    public const string RiskLevel = "riskLevel";
    public const string DefaultSort = Ticker;

    public static readonly IReadOnlySet<string> SortFields =
        new HashSet<string>([Ticker, ExpenseRatio, RiskLevel], StringComparer.Ordinal);
}
