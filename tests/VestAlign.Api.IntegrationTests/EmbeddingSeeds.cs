using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VestAlign.Application.Features.Embeddings;
using VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;
using VestAlign.Domain.Embeddings;
using VestAlign.Infrastructure.Embeddings;

namespace VestAlign.Api.IntegrationTests;

/// <summary>Synthetic embeddings seeds (no model, no prospectus text) and a way to ship one to the startup import.</summary>
internal static class EmbeddingSeeds
{
    public const string Model = "synthetic-embed:v1";

    /// <summary>A unit vector along axis <paramref name="axis"/>, plus <paramref name="tilt"/> along the next axis.</summary>
    public static float[] Axis(int axis, float tilt = 0f)
    {
        var vector = new float[EmbeddingModelInfo.StoredDimension];
        vector[axis] = 1f;
        vector[axis + 1] = tilt;
        return vector;
    }

    /// <summary>
    /// A seed with the given chunks and every V1 topic on its own axis from 700 up. Without a fingerprint a chunk gets a
    /// placeholder one (of its id) for tests that do not rebuild chunk text.
    /// </summary>
    public static EmbeddingSeedFile Create(string fileHash, params (string Id, float[] Vector)[] chunks) =>
        Create(fileHash, [.. chunks.Select(c => (c.Id, ChunkFingerprint.Of(c.Id), c.Vector))]);

    /// <summary>Topic <c>i</c> of the V1 list gets <paramref name="topic"/>(i), or its own axis from 700 up.</summary>
    public static EmbeddingSeedFile Create(
        string fileHash, IReadOnlyList<(string Id, string Fingerprint, float[] Vector)> chunks, Func<int, float[]>? topic = null) =>
        new($"prospectus-embeddings-{fileHash[..4]}.json", fileHash, new EmbeddingSeed(
            new EmbeddingSeedHeader(Model, new string('d', 64), EmbeddingModelInfo.StoredDimension, 1, 1,
                new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero), new DateOnly(2026, 12, 5)),
            [.. chunks.Select(c => new SeedChunk(c.Id, c.Fingerprint, VectorEncoding.Encode(c.Vector)))],
            [.. RiskTopics.V1.Topics.Select((t, i) => new SeedTopic(t.Code, VectorEncoding.Encode(topic?.Invoke(i) ?? Axis(700 + i))))]));

    public static Action<IWebHostBuilder> Ship(EmbeddingSeedFile? seed) =>
        builder => builder.ConfigureServices(services => services.AddSingleton<IEmbeddingSeedSource>(new Fixed(seed)));

    private sealed class Fixed(EmbeddingSeedFile? seed) : IEmbeddingSeedSource
    {
        public EmbeddingSeedFile? Load() => seed;
    }
}
