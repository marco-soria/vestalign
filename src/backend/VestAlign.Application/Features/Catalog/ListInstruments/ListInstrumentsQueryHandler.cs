using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Common.Paging;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog.ListInstruments;

public sealed class ListInstrumentsQueryHandler(ICatalogReadService catalog)
    : IQueryHandler<ListInstrumentsQuery, Result<InstrumentPage>>
{
    public async Task<Result<InstrumentPage>> Handle(ListInstrumentsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        // The Api imports the catalog before it serves requests; no snapshot here is a fault, not an expected failure.
        var snapshotDate = await catalog.GetLatestSnapshotDateAsync(cancellationToken)
            ?? throw new InvalidOperationException("The catalog has not been imported.");
        var filter = new InstrumentFilter(
            query.AssetClass is null ? null : Enum.Parse<AssetClass>(query.AssetClass), query.MaxRiskLevel, query.Active);
        var page = await catalog.ListAsync(
            filter, query.Paging, SortOrder.Parse(query.Paging.Sort ?? ListInstrumentsQuery.DefaultSort), cancellationToken);
        return new InstrumentPage(
            page.Items, page.Page, page.PageSize, page.TotalCount, snapshotDate, CatalogAttribution.For(snapshotDate), Disclaimer.Text);
    }
}
