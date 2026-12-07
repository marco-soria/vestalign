namespace VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;

/// <summary>
/// A prospectus embeddings seed (<c>samples/embeddings/</c>) as its JSON reads, before validation (ADR-0009). Vectors stay
/// base64 strings (float32 little-endian) so the importer reports a bad one as a field error. No text is stored.
/// </summary>
public sealed record EmbeddingSeed(EmbeddingSeedHeader Header, IReadOnlyList<SeedChunk> Chunks, IReadOnlyList<SeedTopic> Topics);

/// <summary>The model and the policy versions the vectors were computed with; field meanings in <c>samples/embeddings/README.md</c>.</summary>
public sealed record EmbeddingSeedHeader(
    string Model,
    string ModelDigest,
    int Dimension,
    int ChunkingPolicyVersion,
    int RiskTopicsVersion,
    DateTimeOffset CreatedAt,
    DateOnly CatalogSnapshotDate);

/// <summary>
/// One prospectus chunk: its id (<c>ticker:hashPrefix:section:index</c>), the fingerprint of its text (16 hex characters
/// of SHA-256, never the text) and its vector.
/// </summary>
public sealed record SeedChunk(string Id, string Fingerprint, string Vector);

/// <summary>One risk topic of the seed's topic list: its code and the vector of its query text.</summary>
public sealed record SeedTopic(string Code, string Vector);

/// <summary>The seed the startup import applies, the SHA-256 of its file (lower-case hex) and the file name.</summary>
public sealed record EmbeddingSeedFile(string FileName, string FileHash, EmbeddingSeed Seed);
