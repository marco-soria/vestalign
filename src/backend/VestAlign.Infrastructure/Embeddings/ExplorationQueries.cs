using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Features.Exploration;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Embeddings;

/// <summary>
/// Exact cosine queries (Brief #18). Every distance is computed over a CTE of the given chunk ids, never in an
/// <c>ORDER BY embedding &lt;=&gt; …</c> on the table, so the HNSW index (approximate, and blind to the id filter) is
/// never used: with a few hundred rows an exact scan is cheap and the results are complete.
/// </summary>
internal sealed class ExplorationQueries(VestAlignDbContext db) : IExplorationQueries
{
    public async Task<IReadOnlyList<SemanticMatch>> SimilarAsync(
        IReadOnlyCollection<string> sourceChunkIds, IReadOnlyCollection<string> candidateChunkIds, int take, CancellationToken cancellationToken)
    {
        string[] source = [.. sourceChunkIds];
        string[] candidates = [.. candidateChunkIds];
        var rows = await db.Database.SqlQuery<MatchRow>($"""
            WITH source AS (
                SELECT avg(embedding) AS centroid FROM vestalign.prospectus_chunk_embeddings WHERE chunk_id = ANY({source})
            ), chunks AS MATERIALIZED (
                SELECT e.ticker, e.chunk_id, e.embedding <=> (SELECT centroid FROM source) AS distance, e.embedding
                FROM vestalign.prospectus_chunk_embeddings e WHERE e.chunk_id = ANY({candidates})
            ), ranked AS (
                SELECT ticker, avg(embedding) <=> (SELECT centroid FROM source) AS distance FROM chunks GROUP BY ticker
            ), best AS (
                SELECT DISTINCT ON (ticker) ticker, chunk_id FROM chunks ORDER BY ticker, distance, chunk_id COLLATE "C"
            )
            SELECT r.ticker AS ticker, b.chunk_id AS chunk_id
            FROM ranked r JOIN best b ON b.ticker = r.ticker
            ORDER BY r.distance, r.ticker COLLATE "C"
            LIMIT {take}
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(r => new SemanticMatch(r.Ticker, r.ChunkId))];
    }

    public async Task<IReadOnlyList<SemanticMatch>> TopicAsync(
        string topicCode, IReadOnlyCollection<string> candidateChunkIds, int take, CancellationToken cancellationToken)
    {
        string[] candidates = [.. candidateChunkIds];
        var rows = await db.Database.SqlQuery<MatchRow>($"""
            WITH chunks AS MATERIALIZED (
                SELECT e.ticker, e.chunk_id, e.embedding <=> t.embedding AS distance
                FROM vestalign.prospectus_chunk_embeddings e
                JOIN vestalign.risk_topic_embeddings t ON t.code = {topicCode}
                WHERE e.chunk_id = ANY({candidates})
            ), best AS (
                SELECT DISTINCT ON (ticker) ticker, chunk_id, distance FROM chunks ORDER BY ticker, distance, chunk_id COLLATE "C"
            )
            SELECT ticker AS ticker, chunk_id AS chunk_id FROM best
            ORDER BY distance, ticker COLLATE "C"
            LIMIT {take}
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(r => new SemanticMatch(r.Ticker, r.ChunkId))];
    }

    // Snake-case columns, mapped by the naming convention.
    private sealed record MatchRow(string Ticker, string ChunkId);
}
