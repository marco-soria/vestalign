namespace VestAlign.Domain.Catalog;

public readonly record struct CatalogSnapshotId(Guid Value)
{
    public static CatalogSnapshotId New() => new(Guid.CreateVersion7());
}
