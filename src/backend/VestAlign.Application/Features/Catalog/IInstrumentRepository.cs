using VestAlign.Domain.Catalog;

namespace VestAlign.Application.Features.Catalog;

/// <summary>Writes of the <see cref="Instrument"/> aggregate. Instruments are never deleted.</summary>
public interface IInstrumentRepository
{
    /// <summary>Every instrument, active or not, tracked for changes. The catalog is small (tens of rows).</summary>
    Task<IReadOnlyList<Instrument>> ListAllAsync(CancellationToken cancellationToken);

    /// <summary>The instrument, active or not, tracked for changes; null when no instrument has this ticker.</summary>
    Task<Instrument?> GetByTickerAsync(Ticker ticker, CancellationToken cancellationToken);

    void Add(Instrument instrument);

    /// <summary>The concurrency version of a tracked instrument as read or as last saved (the ETag value without quotes).</summary>
    string GetVersion(Instrument instrument);
}
