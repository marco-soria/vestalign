using Microsoft.Extensions.AI;
using VestAlign.Domain.Embeddings;

namespace VestAlign.EmbeddingTool;

/// <summary>
/// The pinned model and its task prefixes. nomic-embed-text expects <c>search_document: </c> before a text to be found
/// and <c>search_query: </c> before a query; the prefixes are added here and never stored. Any runtime feature that
/// embeds a query must use this model and the query prefix, or regenerate the seed first.
/// </summary>
internal sealed class NomicEmbedder(IEmbeddingGenerator<string, Embedding<float>> generator)
{
    /// <summary>Apache 2.0, 768 dimensions, about 274 MB, CPU is enough (Brief #17).</summary>
    public const string ModelName = "nomic-embed-text:v1.5";

    /// <summary>The Ollama digest of <see cref="ModelName"/> (sha256 of its registry manifest, checked on 2026-12-07).</summary>
    public const string ModelDigest = "0a109f422b47e3a30ba2b10eca18548e944e8a23073ee3f3e947efcf3c45e59f";

    public const int Dimension = 768;

    private const int BatchSize = 16;

    public Task<List<float[]>> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken) =>
        EmbedAsync(texts.Select(t => "search_document: " + t), cancellationToken);

    public Task<List<float[]>> EmbedQueriesAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken) =>
        EmbedAsync(texts.Select(t => "search_query: " + t), cancellationToken);

    private async Task<List<float[]>> EmbedAsync(IEnumerable<string> inputs, CancellationToken cancellationToken)
    {
        var vectors = new List<float[]>();
        foreach (var batch in inputs.Chunk(BatchSize))
        {
            var embeddings = await generator.GenerateAsync(batch, cancellationToken: cancellationToken);
            if (embeddings.Count != batch.Length)
            {
                throw new InvalidOperationException($"The model returned {embeddings.Count} vectors for {batch.Length} inputs.");
            }

            foreach (var embedding in embeddings)
            {
                // The column is vector(768): a model of another dimension needs a migration, not a seed.
                if (embedding.Vector.Length != Dimension || Dimension != EmbeddingModelInfo.StoredDimension)
                {
                    throw new InvalidOperationException(
                        $"The model returned {embedding.Vector.Length} dimensions; the stored column has {EmbeddingModelInfo.StoredDimension}.");
                }

                vectors.Add(embedding.Vector.ToArray());
            }
        }

        return vectors;
    }
}
