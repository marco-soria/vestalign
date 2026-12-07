using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Features.Catalog;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Prospectuses.GetProspectus;

/// <summary>404 <c>Instrument.NotFound</c> for an unknown or malformed ticker, 404 <c>Prospectus.NotIngested</c> before the first ingestion.</summary>
public sealed class GetProspectusQueryHandler(IProspectusReadService prospectuses, ICatalogReadService catalog)
    : IQueryHandler<GetProspectusQuery, Result<ProspectusResponse>>
{
    public async Task<Result<ProspectusResponse>> Handle(GetProspectusQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var ticker = Ticker.Create(query.Ticker);
        if (ticker.IsFailure)
        {
            return Instrument.NotFound;
        }

        return await prospectuses.GetCurrentAsync(ticker.Value, cancellationToken) is { } prospectus
            ? prospectus
            : await ProspectusLookup.NoDocumentErrorAsync(catalog, ticker.Value, cancellationToken);
    }
}
