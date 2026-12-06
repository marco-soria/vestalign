using System.Globalization;
using Microsoft.Extensions.Caching.Hybrid;
using VestAlign.Application.Features.Catalog;

namespace VestAlign.Infrastructure.Catalog;

/// <summary>
/// The active catalog in HybridCache (in memory only), one entry per snapshot date. Every entry carries one tag, so an
/// import or an admin change drops them all at once.
/// </summary>
internal sealed class HybridCatalogCache(HybridCache cache, ICatalogReadService catalog) : ICatalogCache
{
    public const string Tag = "catalog";

    public async ValueTask<IReadOnlyList<InstrumentDetail>> GetActiveAsync(CancellationToken cancellationToken)
    {
        var snapshotDate = await catalog.GetLatestSnapshotDateAsync(cancellationToken);
        var key = string.Create(CultureInfo.InvariantCulture, $"catalog:active:{snapshotDate:yyyy-MM-dd}");
        return await cache.GetOrCreateAsync(
            key,
            catalog,
            static async (reads, ct) => await reads.ListActiveAsync(ct),
            tags: [Tag],
            cancellationToken: cancellationToken);
    }

    public ValueTask InvalidateAsync(CancellationToken cancellationToken) => cache.RemoveByTagAsync(Tag, cancellationToken);
}
