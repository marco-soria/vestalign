using VestAlign.Domain.Prospectuses;

namespace VestAlign.Application.Features.Exploration;

/// <summary>A stored chunk vector that matches the chunk rebuilt now (<c>UsableChunks</c>), with that chunk's text.</summary>
public sealed record UsableChunk(string Id, string Ticker, SectionKind Section, string Text);

/// <summary>Every usable chunk and the model of the stored vectors (null before the first seed import).</summary>
public sealed record UsableChunkSet(string? Model, IReadOnlyList<UsableChunk> Chunks);

/// <summary>
/// The usable-chunk set in HybridCache (Brief #18). Invalidate after a write that changes a current document or the
/// stored vectors, once it is committed.
/// </summary>
public interface IUsableChunkCache
{
    ValueTask<UsableChunkSet> GetAsync(CancellationToken cancellationToken);

    ValueTask InvalidateAsync(CancellationToken cancellationToken);
}

/// <summary>One fund of a semantic result, in rank order, with the id of its best-matching chunk.</summary>
public sealed record SemanticMatch(string Ticker, string ChunkId);

/// <summary>
/// Exact pgvector queries (cosine distance) over the given chunk ids only; ties break by ticker, then chunk id (ordinal).
/// </summary>
public interface IExplorationQueries
{
    /// <summary>
    /// The candidate funds whose centroid (average of their chunk vectors) is closest to the source centroid; the best
    /// chunk of each is its chunk closest to the source centroid.
    /// </summary>
    Task<IReadOnlyList<SemanticMatch>> SimilarAsync(
        IReadOnlyCollection<string> sourceChunkIds, IReadOnlyCollection<string> candidateChunkIds, int take, CancellationToken cancellationToken);

    /// <summary>The candidate funds ranked by their chunk closest to the topic vector; empty when the topic has no vector.</summary>
    Task<IReadOnlyList<SemanticMatch>> TopicAsync(
        string topicCode, IReadOnlyCollection<string> candidateChunkIds, int take, CancellationToken cancellationToken);
}
