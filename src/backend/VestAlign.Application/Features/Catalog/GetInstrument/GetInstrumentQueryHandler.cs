using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog.GetInstrument;

/// <summary>A malformed ticker cannot name an instrument, so it is <see cref="Instrument.NotFound"/> as well.</summary>
public sealed class GetInstrumentQueryHandler(ICatalogReadService catalog) : IQueryHandler<GetInstrumentQuery, Result<VersionedInstrument>>
{
    public async Task<Result<VersionedInstrument>> Handle(GetInstrumentQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var ticker = Ticker.Create(query.Ticker);
        return ticker.IsSuccess && await catalog.GetVersionedAsync(ticker.Value, cancellationToken) is { } instrument
            ? instrument
            : Instrument.NotFound;
    }
}
