using Pgvector;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Infrastructure.Embeddings;

/// <summary>
/// One stored chunk vector (ADR-0009). The id's parts are columns too, so a query can match
/// <see cref="DocumentHashPrefix"/> with the instrument's current document and <see cref="TextFingerprint"/> with the
/// chunk rebuilt from it (stale vectors are skipped at query time).
/// </summary>
internal sealed class ProspectusChunkEmbedding
{
    public required string ChunkId { get; init; }

    public required string Ticker { get; init; }

    public required string DocumentHashPrefix { get; init; }

    public required SectionKind Section { get; init; }

    public required int ChunkIndex { get; init; }

    public required string TextFingerprint { get; init; }

    public required string Model { get; init; }

    public required Vector Embedding { get; init; }
}

/// <summary>The stored query vector of one risk topic.</summary>
internal sealed class RiskTopicEmbedding
{
    public required string Code { get; init; }

    public required string Model { get; init; }

    public required Vector Embedding { get; init; }
}

/// <summary>The record of one seed import, by the SHA-256 of the seed file.</summary>
internal sealed class EmbeddingSeedImportRecord
{
    public required string SeedFileHash { get; init; }

    public required string FileName { get; init; }

    public required string Model { get; init; }

    public required DateTimeOffset ImportedAt { get; init; }

    public required int ChunkCount { get; init; }

    public required int TopicCount { get; init; }
}
