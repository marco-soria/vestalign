using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog.GetInstrument;

/// <summary>A malformed ticker cannot name an instrument, so it is <see cref="Instrument.NotFound"/> as well.</summary>
public sealed class GetInstrumentQueryHandler(ICatalogReadService catalog) : IQueryHandler<GetInstrumentQuery, Result<InstrumentDetail>>
{
    public async Task<Result<InstrumentDetail>> Handle(GetInstrumentQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var ticker = Ticker.Create(query.Ticker);
        return ticker.IsSuccess && await catalog.GetAsync(ticker.Value, cancellationToken) is { } instrument
            ? instrument
            : Instrument.NotFound;
    }
}
