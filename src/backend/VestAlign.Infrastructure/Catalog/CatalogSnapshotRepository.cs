using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Features.Catalog;
using VestAlign.Domain.Catalog;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Catalog;

internal sealed class CatalogSnapshotRepository(VestAlignDbContext db) : ICatalogSnapshotRepository
{
    public Task<CatalogSnapshot?> GetLatestAsync(CancellationToken cancellationToken) =>
        db.Set<CatalogSnapshot>().OrderByDescending(s => s.SnapshotDate).FirstOrDefaultAsync(cancellationToken);

    public void Add(CatalogSnapshot snapshot) => db.Set<CatalogSnapshot>().Add(snapshot);
}
