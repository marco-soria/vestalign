using VestAlign.Domain.Catalog;

namespace VestAlign.Application.Features.Catalog;

/// <summary>Writes of the <see cref="Instrument"/> aggregate. Instruments are never deleted.</summary>
public interface IInstrumentRepository
{
    /// <summary>Every instrument, active or not, tracked for changes. The catalog is small (tens of rows).</summary>
    Task<IReadOnlyList<Instrument>> ListAllAsync(CancellationToken cancellationToken);

    void Add(Instrument instrument);
}
