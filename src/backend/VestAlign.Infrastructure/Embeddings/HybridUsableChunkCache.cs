using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using VestAlign.Application.Features.Exploration;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Embeddings;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Embeddings;

/// <summary>
/// The usable-chunk set (Brief #18, VA-R-031): chunks rebuilt from the current documents with the current policy, kept
/// only where a stored vector has the same id and fingerprint (<see cref="UsableChunks"/>). One HybridCache entry with
/// one tag, dropped after an ingestion or a seed import.
/// </summary>
internal sealed class HybridUsableChunkCache(HybridCache cache, VestAlignDbContext db, IProspectusReadService prospectuses)
    : IUsableChunkCache
{
    public const string Tag = "usable-chunks";
    private const string Key = "exploration:usable-chunks";

    // Backstop: a read that started before an ingestion committed can store the old set after the invalidation (VA-R).
    private static readonly HybridCacheEntryOptions Options = new()
    {
        Expiration = TimeSpan.FromMinutes(15),
        LocalCacheExpiration = TimeSpan.FromMinutes(15),
    };

    public ValueTask<UsableChunkSet> GetAsync(CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(Key, this, static (self, ct) => new ValueTask<UsableChunkSet>(self.BuildAsync(ct)), Options, [Tag], cancellationToken);

    public ValueTask InvalidateAsync(CancellationToken cancellationToken) => cache.RemoveByTagAsync(Tag, cancellationToken);

    private async Task<UsableChunkSet> BuildAsync(CancellationToken cancellationToken)
    {
        var policy = ChunkingPolicies.Current;
        var stored = await db.Set<ProspectusChunkEmbedding>().AsNoTracking()
            .Select(e => new { e.ChunkId, e.TextFingerprint, e.Model })
            .ToListAsync(cancellationToken);
        var documents = await prospectuses.GetCurrentSectionsAsync(policy.Sections, cancellationToken);
        var rebuilt = documents.SelectMany(d => Chunker.Chunk(policy, d.Ticker, d.Hash, d.Sections)).ToList();
        var usable = UsableChunks.Ids(rebuilt, stored.Select(s => new StoredChunk(s.ChunkId, s.TextFingerprint)));
        return new UsableChunkSet(
            stored.FirstOrDefault()?.Model,
            [.. rebuilt
                .Where(c => usable.Contains(c.Id.ToString()))
                .Select(c => new UsableChunk(c.Id.ToString(), c.Id.Ticker.Value, c.Id.Section, c.Text))]);
    }
}
