using VestAlign.Domain.Catalog;

namespace VestAlign.Application.Features.Catalog;

/// <summary>Writes of <see cref="CatalogSnapshot"/>, one per import; add only.</summary>
public interface ICatalogSnapshotRepository
{
    /// <summary>The snapshot with the newest snapshot date, or null before the first import.</summary>
    Task<CatalogSnapshot?> GetLatestAsync(CancellationToken cancellationToken);

    void Add(CatalogSnapshot snapshot);
}
