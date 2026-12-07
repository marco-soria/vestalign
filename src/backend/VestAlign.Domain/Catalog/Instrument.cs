using VestAlign.Domain.Common;

namespace VestAlign.Domain.Catalog;

/// <summary>
/// A fund or ETF of the catalog, identified by its ticker. Catalog imports refresh its <see cref="Attributes"/>;
/// <see cref="IsActive"/> is changed only by <see cref="Activate"/> and <see cref="Deactivate"/> (an admin in #13, or
/// an import when the instrument left the snapshot). Never deleted: recommendation snapshots may point to it.
/// </summary>
public sealed class Instrument : AggregateRoot
{
    public static readonly Error NotFound = Error.NotFound("Instrument.NotFound", "The instrument does not exist.");

    public static readonly Error VersionRequired = Error.PreconditionRequired(
        "Instrument.VersionRequired", "Send the instrument's ETag in If-Match.");

    public static readonly Error VersionMismatch = Error.PreconditionFailed(
        "Instrument.VersionMismatch", "The instrument changed since it was read.");

    private Instrument(InstrumentId id, Ticker ticker, InstrumentAttributes attributes, DateOnly lastSnapshotDate)
    {
        Id = id;
        Ticker = ticker;
        Attributes = attributes;
        LastSnapshotDate = lastSnapshotDate;
        IsActive = true;
    }

#pragma warning disable CS8618 // EF Core materialises through this constructor and sets every property.
    private Instrument()
    {
    }
#pragma warning restore CS8618

    public InstrumentId Id { get; private set; }

    public Ticker Ticker { get; private set; }

    public InstrumentAttributes Attributes { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>The newest catalog snapshot this instrument was part of.</summary>
    public DateOnly LastSnapshotDate { get; private set; }

    /// <summary>A new instrument starts active.</summary>
    public static Instrument Create(Ticker ticker, InstrumentAttributes attributes, DateOnly snapshotDate)
    {
        ArgumentNullException.ThrowIfNull(ticker);
        ArgumentNullException.ThrowIfNull(attributes);
        return new Instrument(InstrumentId.New(), ticker, attributes, snapshotDate);
    }

    /// <summary>Takes the snapshot's attributes and keeps <see cref="IsActive"/>; true when an attribute changed.</summary>
    public bool ApplySnapshot(InstrumentAttributes attributes, DateOnly snapshotDate)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        var changed = attributes != Attributes;
        Attributes = attributes;
        LastSnapshotDate = snapshotDate;
        return changed;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
