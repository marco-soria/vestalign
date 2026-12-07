using Microsoft.EntityFrameworkCore;
using Pgvector;
using VestAlign.Application.Features.Embeddings;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Embeddings;

/// <summary>Embeddings are catalog data, not user-owned: no <c>owner_id</c> (AGENTS.md rule 6 does not apply).</summary>
internal sealed class EmbeddingSeedRepository(VestAlignDbContext db) : IEmbeddingSeedRepository
{
    public Task<bool> WasImportedAsync(string fileHash, CancellationToken cancellationToken) =>
        db.Set<EmbeddingSeedImportRecord>().AnyAsync(i => i.SeedFileHash == fileHash, cancellationToken);

    public async Task ReplaceAllAsync(
        IReadOnlyList<ChunkVector> chunks, IReadOnlyList<TopicVector> topics, EmbeddingSeedImport import, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(topics);
        ArgumentNullException.ThrowIfNull(import);
        // The retrying strategy (Aspire's EnrichNpgsqlDbContext) replays the whole unit on a transient failure.
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async ct =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await db.Set<ProspectusChunkEmbedding>().ExecuteDeleteAsync(ct);
            await db.Set<RiskTopicEmbedding>().ExecuteDeleteAsync(ct);
            db.Set<ProspectusChunkEmbedding>().AddRange(chunks.Select(c => new ProspectusChunkEmbedding
            {
                ChunkId = c.Id.ToString(),
                Ticker = c.Id.Ticker.Value,
                DocumentHashPrefix = c.Id.HashPrefix,
                Section = c.Id.Section,
                ChunkIndex = c.Id.Index,
                TextFingerprint = c.Fingerprint,
                Model = import.Model,
                Embedding = new Vector(c.Vector),
            }));
            db.Set<RiskTopicEmbedding>().AddRange(topics.Select(t => new RiskTopicEmbedding
            {
                Code = t.Code,
                Model = import.Model,
                Embedding = new Vector(t.Vector),
            }));
            db.Set<EmbeddingSeedImportRecord>().Add(new EmbeddingSeedImportRecord
            {
                SeedFileHash = import.FileHash,
                FileName = import.FileName,
                Model = import.Model,
                ImportedAt = import.ImportedAt,
                ChunkCount = import.ChunkCount,
                TopicCount = import.TopicCount,
            });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }, cancellationToken);
        // The rows are written once and never read through this context again.
        db.ChangeTracker.Clear();
    }
}
