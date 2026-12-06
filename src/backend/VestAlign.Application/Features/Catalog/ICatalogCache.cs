namespace VestAlign.Application.Features.Catalog;

/// <summary>The active catalog held in memory for eligibility and ranking (Phase 3). Changes to the catalog invalidate it.</summary>
public interface ICatalogCache
{
    ValueTask<IReadOnlyList<InstrumentDetail>> GetActiveAsync(CancellationToken cancellationToken);

    ValueTask InvalidateAsync(CancellationToken cancellationToken);
}
