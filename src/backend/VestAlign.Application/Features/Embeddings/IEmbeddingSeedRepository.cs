using VestAlign.Domain.Embeddings;

namespace VestAlign.Application.Features.Embeddings;

/// <summary>A validated chunk vector and the fingerprint of the text it was computed from, ready to store.</summary>
public sealed record ChunkVector(ChunkId Id, string Fingerprint, float[] Vector);

/// <summary>A validated risk topic vector, ready to store.</summary>
public sealed record TopicVector(string Code, float[] Vector);

/// <summary>What one seed import wrote; also the record of the import.</summary>
public sealed record EmbeddingSeedImport(
    string FileHash, string FileName, string Model, DateTimeOffset ImportedAt, int ChunkCount, int TopicCount);

/// <summary>
/// The stored vectors (catalog data, not user-owned). They are replaced as a whole by each new seed; nothing else writes
/// them.
/// </summary>
public interface IEmbeddingSeedRepository
{
    /// <summary>True when a seed file with this hash was imported before.</summary>
    Task<bool> WasImportedAsync(string fileHash, CancellationToken cancellationToken);

    /// <summary>Deletes every stored vector, writes the given ones and records the import, in one transaction.</summary>
    Task ReplaceAllAsync(
        IReadOnlyList<ChunkVector> chunks, IReadOnlyList<TopicVector> topics, EmbeddingSeedImport import, CancellationToken cancellationToken);
}
