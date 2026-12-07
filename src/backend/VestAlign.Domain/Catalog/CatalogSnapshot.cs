namespace VestAlign.Domain.Catalog;

/// <summary>One catalog import: which manifest was applied, when, and what it changed. Immutable.</summary>
public sealed class CatalogSnapshot : Common.AggregateRoot
{
    /// <summary>Nothing to evaluate against before the first import (409).</summary>
    public static readonly Common.Error NotImported =
        Common.Error.Conflict("Catalog.NotImported", "No catalog snapshot has been imported yet.");

    private CatalogSnapshot(
        CatalogSnapshotId id, DateOnly snapshotDate, string source, DateTimeOffset importedAt, int added, int updated, int deactivated)
    {
        Id = id;
        SnapshotDate = snapshotDate;
        Source = source;
        ImportedAt = importedAt;
        Added = added;
        Updated = updated;
        Deactivated = deactivated;
    }

#pragma warning disable CS8618 // EF Core materialises through this constructor and sets every property.
    private CatalogSnapshot()
    {
    }
#pragma warning restore CS8618

    public CatalogSnapshotId Id { get; private set; }

    public DateOnly SnapshotDate { get; private set; }

    public string Source { get; private set; }

    public DateTimeOffset ImportedAt { get; private set; }

    public int Added { get; private set; }

    public int Updated { get; private set; }

    public int Deactivated { get; private set; }

    public static CatalogSnapshot Record(
        DateOnly snapshotDate, string source, DateTimeOffset importedAt, int added, int updated, int deactivated)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        return new CatalogSnapshot(CatalogSnapshotId.New(), snapshotDate, source, importedAt, added, updated, deactivated);
    }
}
