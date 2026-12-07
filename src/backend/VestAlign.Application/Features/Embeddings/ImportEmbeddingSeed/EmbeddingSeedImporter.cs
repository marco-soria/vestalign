using System.Globalization;
using VestAlign.Domain.Common;
using VestAlign.Domain.Embeddings;

namespace VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;

/// <summary>What an import did. <see cref="Imported"/> is false when a seed file with the same hash was imported before.</summary>
public sealed record EmbeddingSeedImportResult(string FileName, bool Imported, int Chunks, int Topics);

/// <summary>
/// Applies the shipped embeddings seed (Brief #17): validates it, then, when its file hash is new, replaces every stored
/// vector in one transaction. Stale vectors are not filtered here: each keeps its document hash prefix and a query
/// uses it only while it matches the instrument's current document (ADR-0009). The seed is validated even when it was
/// already imported, so a broken file never goes unnoticed. Callers serialise imports (the startup advisory lock).
/// </summary>
public sealed class EmbeddingSeedImporter(IEmbeddingSeedRepository repository, TimeProvider time)
{
    public const string DimensionMismatchCode = "Embeddings.DimensionMismatch";
    public const string VersionUnknownCode = "Embeddings.VersionUnknown";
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

        if (ChunkingPolicies.Find(header.ChunkingPolicyVersion) is null)
        {
            errors.Add(new FieldError("header.chunkingPolicyVersion", VersionUnknownCode, "No chunking policy has this version."));
        }

        var topicSet = RiskTopics.Find(header.RiskTopicsVersion);
        if (topicSet is null)
        {
            errors.Add(new FieldError("header.riskTopicsVersion", VersionUnknownCode, "No risk topic list has this version."));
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

            var vector = Decode(errors, field, entry.Vector);
            if (id.IsSuccess && vector is not null)
            {
                chunks.Add(new ChunkVector(id.Value, vector));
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
