using System.Globalization;
using VestAlign.Application.Features.Exploration;
using VestAlign.Domain.Common;
using VestAlign.Domain.Embeddings;

namespace VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;

/// <summary>What an import did. <see cref="Imported"/> is false when a seed file with the same hash was imported before.</summary>
public sealed record EmbeddingSeedImportResult(string FileName, bool Imported, int Chunks, int Topics);

/// <summary>
/// Applies the shipped embeddings seed (Brief #17): validates it, then, when its file hash is new, replaces every stored
/// vector in one transaction. Stale vectors are not filtered here: each keeps its document hash prefix and text
/// fingerprint, and a query uses it only while both match the chunk rebuilt from the current document
/// (<see cref="UsableChunks"/>, ADR-0009). The seed is validated even when it was
/// already imported, so a broken file never goes unnoticed. Callers serialise imports (the startup advisory lock).
/// </summary>
public sealed class EmbeddingSeedImporter(IEmbeddingSeedRepository repository, IUsableChunkCache usableChunks, TimeProvider time)
{
    public const string DimensionMismatchCode = "Embeddings.DimensionMismatch";
    public const string VersionMismatchCode = "Embeddings.VersionMismatch";
    public const string FingerprintInvalidCode = "Embeddings.FingerprintInvalid";
    public const string VectorInvalidCode = "Embeddings.VectorInvalid";
    public const string DuplicateCode = "Embeddings.Duplicate";
    public const string TopicUnknownCode = "Embeddings.TopicUnknown";
    public const string TopicMissingCode = "Embeddings.TopicMissing";
    public const string EmptyCode = "Embeddings.SeedEmpty";

    public async Task<Result<EmbeddingSeedImportResult>> ImportAsync(EmbeddingSeedFile file, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);
        var parsed = Parse(file.Seed);
        if (parsed.IsFailure)
        {
            return parsed.Error;
        }

        var (chunks, topics) = parsed.Value;
        if (await repository.WasImportedAsync(file.FileHash, cancellationToken))
        {
            return new EmbeddingSeedImportResult(file.FileName, false, chunks.Count, topics.Count);
        }

        var import = new EmbeddingSeedImport(
            file.FileHash, file.FileName, file.Seed.Header.Model, time.GetUtcNow(), chunks.Count, topics.Count);
        await repository.ReplaceAllAsync(chunks, topics, import, cancellationToken);
        await usableChunks.InvalidateAsync(cancellationToken);
        return new EmbeddingSeedImportResult(file.FileName, true, chunks.Count, topics.Count);
    }

    /// <summary>Every field checked; all errors returned at once, named like the JSON (<c>chunks[i].vector</c>).</summary>
    public static Result<(IReadOnlyList<ChunkVector> Chunks, IReadOnlyList<TopicVector> Topics)> Parse(EmbeddingSeed seed)
    {
        ArgumentNullException.ThrowIfNull(seed);
        var errors = new List<FieldError>();
        var header = seed.Header;
        if (EmbeddingModelInfo.Create(header.Model, header.ModelDigest, header.Dimension).IsFailure)
        {
            errors.Add(new FieldError("header.model", EmbeddingModelInfo.Invalid.Code, EmbeddingModelInfo.Invalid.Message));
        }

        if (header.Dimension != EmbeddingModelInfo.StoredDimension)
        {
            // The column is vector(768); a seed of another model needs a new migration first.
            errors.Add(new FieldError("header.dimension", DimensionMismatchCode, "The dimension differs from the stored vector column."));
            return new ValidationError(errors);
        }

        // The Api rebuilds chunks and topics with the policies in code: a seed of other versions would not match them.
        if (header.ChunkingPolicyVersion != ChunkingPolicies.Current.Version)
        {
            errors.Add(new FieldError("header.chunkingPolicyVersion", VersionMismatchCode,
                "The chunking policy version differs from the current one; regenerate the seed."));
        }

        var topicSet = header.RiskTopicsVersion == RiskTopics.Current.Version ? RiskTopics.Current : null;
        if (topicSet is null)
        {
            errors.Add(new FieldError("header.riskTopicsVersion", VersionMismatchCode,
                "The risk topic list version differs from the current one; regenerate the seed."));
        }

        if (seed.Chunks is not { Count: > 0 })
        {
            errors.Add(new FieldError("chunks", EmptyCode, "The seed has no chunks."));
        }

        var chunks = new List<ChunkVector>();
        var chunkIds = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < (seed.Chunks?.Count ?? 0); i++)
        {
            var field = string.Create(CultureInfo.InvariantCulture, $"chunks[{i}].");
            var entry = seed.Chunks![i];
            var id = ChunkId.Parse(entry.Id);
            if (id.IsFailure)
            {
                errors.Add(new FieldError(field + "id", ChunkId.Invalid.Code, ChunkId.Invalid.Message));
            }
            else if (!chunkIds.Add(entry.Id))
            {
                errors.Add(new FieldError(field + "id", DuplicateCode, "The id is listed more than once."));
            }

            var fingerprintValid = ChunkFingerprint.IsValid(entry.Fingerprint);
            if (!fingerprintValid)
            {
                errors.Add(new FieldError(field + "fingerprint", FingerprintInvalidCode, "A fingerprint is 16 lower-case hex characters."));
            }

            var vector = Decode(errors, field, entry.Vector);
            if (id.IsSuccess && fingerprintValid && vector is not null)
            {
                chunks.Add(new ChunkVector(id.Value, entry.Fingerprint, vector));
            }
        }

        var topics = new List<TopicVector>();
        var known = topicSet?.Topics.Select(t => t.Code).ToHashSet(StringComparer.Ordinal) ?? [];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < (seed.Topics?.Count ?? 0); i++)
        {
            var field = string.Create(CultureInfo.InvariantCulture, $"topics[{i}].");
            var entry = seed.Topics![i];
            if (topicSet is not null && !known.Contains(entry.Code))
            {
                errors.Add(new FieldError(field + "code", TopicUnknownCode, "The topic is not in the seed's topic list."));
            }
            else if (!seen.Add(entry.Code))
            {
                errors.Add(new FieldError(field + "code", DuplicateCode, "The topic is listed more than once."));
            }

            if (Decode(errors, field, entry.Vector) is { } vector)
            {
                topics.Add(new TopicVector(entry.Code, vector));
            }
        }

        if (topicSet is not null && !known.IsSubsetOf(seen))
        {
            errors.Add(new FieldError("topics", TopicMissingCode, "Every topic of the seed's topic list needs a vector."));
        }

        return errors.Count > 0
            ? new ValidationError(errors)
            : ((IReadOnlyList<ChunkVector>)chunks, (IReadOnlyList<TopicVector>)topics);
    }

    private static float[]? Decode(List<FieldError> errors, string field, string? base64)
    {
        var vector = VectorEncoding.TryDecode(base64, EmbeddingModelInfo.StoredDimension);
        if (vector is null)
        {
            errors.Add(new FieldError(field + "vector", VectorInvalidCode,
                "The vector is not base64 float32 little-endian of the seed's dimension with finite values."));
        }

        return vector;
    }
}
