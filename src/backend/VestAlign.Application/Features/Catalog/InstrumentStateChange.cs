using Microsoft.Extensions.Logging;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Features.Catalog;

/// <summary>
/// Activate or deactivate with optimistic concurrency (ADR-0004): a missing version is <see cref="Instrument.VersionRequired"/>,
/// a version other than the stored one <see cref="Instrument.VersionMismatch"/>. The version is checked before the
/// state, so two admins acting on the same version get one success and one 412 even when the second request starts
/// after the first finished. Already in the target state: success without a write. A change saves at once (to return
/// the new version and to map a lost race to a 412) and invalidates the cached active catalog.
/// </summary>
public sealed partial class InstrumentStateChange(
    IInstrumentRepository instruments,
    IUnitOfWork unitOfWork,
    ICatalogCache cache,
    ILogger<InstrumentStateChange> logger)
{
    public async Task<Result<string>> ApplyAsync(string ticker, string? expectedVersion, bool active, CancellationToken cancellationToken)
    {
        var parsed = Ticker.Create(ticker);
        if (parsed.IsFailure || await instruments.GetByTickerAsync(parsed.Value, cancellationToken) is not { } instrument)
        {
            return Instrument.NotFound;
        }

        if (expectedVersion is null)
        {
            return Instrument.VersionRequired;
        }

        if (!string.Equals(expectedVersion, instruments.GetVersion(instrument), StringComparison.Ordinal))
        {
            return Instrument.VersionMismatch;
        }

        if (instrument.IsActive == active)
        {
            return instruments.GetVersion(instrument);
        }

        if (active)
        {
            instrument.Activate();
        }
        else
        {
            instrument.Deactivate();
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Instrument.VersionMismatch;
        }

        await cache.InvalidateAsync(cancellationToken);
        LogChanged(logger, parsed.Value.Value, active);
        return instruments.GetVersion(instrument);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Instrument {Ticker} set to active {IsActive}")]
    private static partial void LogChanged(ILogger logger, string ticker, bool isActive);
}
