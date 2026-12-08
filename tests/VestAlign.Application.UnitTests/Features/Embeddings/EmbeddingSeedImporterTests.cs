using Microsoft.Extensions.Time.Testing;
using VestAlign.Application.Features.Embeddings;
using VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;
using VestAlign.Application.UnitTests.Features.Exploration;
using VestAlign.Domain.Common;
using VestAlign.Domain.Embeddings;

namespace VestAlign.Application.UnitTests.Features.Embeddings;

public sealed class EmbeddingSeedImporterTests
{
    private const string ChunkA = "VTI:0123456789ab:PrincipalRisks:0";
    private const string ChunkB = "BND:0123456789ab:InvestmentObjective:0";
    private static readonly string FileHash = new('f', 64);
    private static readonly string FingerprintA = ChunkFingerprint.Of("chunk a");
    private static readonly string FingerprintB = ChunkFingerprint.Of("chunk b");
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeEmbeddingSeedRepository _repository = new();
    private readonly FakeUsableChunkCache _usableChunks = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task ImportAsync_NewHash_ReplacesEverythingInOneCall()
    {
        var result = await Importer().ImportAsync(File(Seed()), _ct);

        Assert.Equal(new EmbeddingSeedImportResult("seed.json", true, 2, 8), result.Value);
        var call = Assert.Single(_repository.Replacements);
        Assert.Equal([ChunkA, ChunkB], call.Chunks.Select(c => c.Id.ToString()));
        Assert.Equal(RiskTopics.V1.Topics.Select(t => t.Code), call.Topics.Select(t => t.Code));
        Assert.Equal(new EmbeddingSeedImport(FileHash, "seed.json", "nomic-embed-text:v1.5", Now, 2, 8), call.Import);
        Assert.Equal(Vector(1), call.Chunks[0].Vector);
        Assert.Equal([FingerprintA, FingerprintB], call.Chunks.Select(c => c.Fingerprint));
    }

    [Fact]
    public async Task ImportAsync_NewOrSameHash_InvalidatesUsableChunksOnlyAfterAReplacement()
    {
        await Importer().ImportAsync(File(Seed()), _ct);
        _repository.Imported.Add(FileHash);
        await Importer().ImportAsync(File(Seed()), _ct);

        Assert.Equal(1, _usableChunks.Invalidations);
    }

    [Fact]
    public async Task ImportAsync_SameHash_WritesNothing()
    {
        _repository.Imported.Add(FileHash);

        var result = await Importer().ImportAsync(File(Seed()), _ct);

        Assert.False(result.Value.Imported);
        Assert.Empty(_repository.Replacements);
    }

    [Fact]
    public async Task ImportAsync_SameHashButInvalidSeed_FailsAnyway()
    {
        _repository.Imported.Add(FileHash);

        var result = await Importer().ImportAsync(File(Seed() with { Chunks = [new SeedChunk("bad", FingerprintA, Encoded(1))] }), _ct);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Parse_WrongDimension_FailsWithDimensionMismatchOnly()
    {
        var seed = Seed() with { Header = Seed().Header with { Dimension = 384 } };

        Assert.Equal([("header.dimension", EmbeddingSeedImporter.DimensionMismatchCode)], Errors(seed));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Parse_ChunkingPolicyVersionOtherThanTheCode_Fails(int version)
    {
        var seed = Seed() with { Header = Seed().Header with { ChunkingPolicyVersion = version } };

        Assert.Equal([("header.chunkingPolicyVersion", EmbeddingSeedImporter.VersionMismatchCode)], Errors(seed));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Parse_RiskTopicsVersionOtherThanTheCode_Fails(int version)
    {
        var seed = Seed() with { Header = Seed().Header with { RiskTopicsVersion = version } };

        Assert.Equal([("header.riskTopicsVersion", EmbeddingSeedImporter.VersionMismatchCode)], Errors(seed));
    }

    [Fact]
    public void Parse_CurrentVersions_AreTheCodesVersions()
    {
        Assert.Equal((ChunkingPolicies.Current.Version, RiskTopics.Current.Version),
            (Seed().Header.ChunkingPolicyVersion, Seed().Header.RiskTopicsVersion));
        Assert.True(EmbeddingSeedImporter.Parse(Seed()).IsSuccess);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0123456789abcde")]
    [InlineData("0123456789ABCDEF")]
    [InlineData("0123456789abcdef0")]
    public void Parse_BadFingerprint_Fails(string fingerprint)
    {
        var seed = Seed() with { Chunks = [new SeedChunk(ChunkA, fingerprint, Encoded(1))] };

        Assert.Equal([("chunks[0].fingerprint", EmbeddingSeedImporter.FingerprintInvalidCode)], Errors(seed));
    }

    [Fact]
    public void Parse_InvalidModel_Fails()
    {
        var seed = Seed() with { Header = Seed().Header with { ModelDigest = "sha256:abc" } };

        Assert.Equal([("header.model", EmbeddingModelInfo.Invalid.Code)], Errors(seed));
    }

    [Fact]
    public void Parse_UnknownTopic_Fails()
    {
        var seed = Seed() with { Topics = [.. Seed().Topics, new SeedTopic("Weather", Encoded(9))] };

        Assert.Equal([("topics[8].code", EmbeddingSeedImporter.TopicUnknownCode)], Errors(seed));
    }

    [Fact]
    public void Parse_MissingTopic_Fails()
    {
        var seed = Seed() with { Topics = [.. Seed().Topics.Skip(1)] };

        Assert.Equal([("topics", EmbeddingSeedImporter.TopicMissingCode)], Errors(seed));
    }

    [Fact]
    public void Parse_DuplicateTopic_Fails()
    {
        var seed = Seed() with { Topics = [.. Seed().Topics, Seed().Topics[0]] };

        Assert.Equal([("topics[8].code", EmbeddingSeedImporter.DuplicateCode)], Errors(seed));
    }

    [Fact]
    public void Parse_BadChunkId_Fails()
    {
        var seed = Seed() with { Chunks = [new SeedChunk("VTI:0123456789ab:Risks:0", FingerprintA, Encoded(1))] };

        Assert.Equal([("chunks[0].id", ChunkId.Invalid.Code)], Errors(seed));
    }

    [Fact]
    public void Parse_DuplicateChunkId_Fails()
    {
        var seed = Seed() with { Chunks = [new SeedChunk(ChunkA, FingerprintA, Encoded(1)), new SeedChunk(ChunkA, FingerprintB, Encoded(2))] };

        Assert.Equal([("chunks[1].id", EmbeddingSeedImporter.DuplicateCode)], Errors(seed));
    }

    [Fact]
    public void Parse_NoChunks_Fails()
    {
        var seed = Seed() with { Chunks = [] };

        Assert.Equal([("chunks", EmbeddingSeedImporter.EmptyCode)], Errors(seed));
    }

    [Theory]
    [InlineData("not base64!")]
    [InlineData("AAAA")]
    [InlineData("")]
    public void Parse_BadVector_Fails(string vector)
    {
        var seed = Seed() with { Chunks = [new SeedChunk(ChunkA, FingerprintA, vector)] };

        Assert.Equal([("chunks[0].vector", EmbeddingSeedImporter.VectorInvalidCode)], Errors(seed));
    }

    [Fact]
    public void Parse_NonFiniteValue_Fails()
    {
        var vector = Vector(1);
        vector[5] = float.NaN;
        var seed = Seed() with { Chunks = [new SeedChunk(ChunkA, FingerprintA, VectorEncoding.Encode(vector))] };

        Assert.Equal([("chunks[0].vector", EmbeddingSeedImporter.VectorInvalidCode)], Errors(seed));
    }

    [Fact]
    public void VectorEncoding_EncodeThenDecode_RoundTripsExactBits()
    {
        float[] vector = [.. Enumerable.Range(0, EmbeddingModelInfo.StoredDimension).Select(i => MathF.Sin(i) * 1e-3f)];
        vector[0] = -0f;
        vector[1] = float.Epsilon;

        var decoded = VectorEncoding.TryDecode(VectorEncoding.Encode(vector), EmbeddingModelInfo.StoredDimension);

        Assert.NotNull(decoded);
        Assert.Equal(vector.Select(BitConverter.SingleToInt32Bits), decoded.Select(BitConverter.SingleToInt32Bits));
    }

    [Fact]
    public void VectorEncoding_Encode_IsLittleEndianFloat32()
    {
        Assert.Equal("AACAPwAAAMA=", VectorEncoding.Encode([1f, -2f]));
    }

    private EmbeddingSeedImporter Importer() => new(_repository, _usableChunks, new FakeTimeProvider(Now));

    private static EmbeddingSeedFile File(EmbeddingSeed seed) => new("seed.json", FileHash, seed);

    private static EmbeddingSeed Seed() => new(
        new EmbeddingSeedHeader("nomic-embed-text:v1.5", new string('d', 64), 768, 1, 1, Now, new DateOnly(2026, 12, 5)),
        [new SeedChunk(ChunkA, FingerprintA, Encoded(1)), new SeedChunk(ChunkB, FingerprintB, Encoded(2))],
        [.. RiskTopics.V1.Topics.Select((t, i) => new SeedTopic(t.Code, Encoded(10 + i)))]);

    private static float[] Vector(int axis)
    {
        var vector = new float[EmbeddingModelInfo.StoredDimension];
        vector[axis] = 1f;
        return vector;
    }

    private static string Encoded(int axis) => VectorEncoding.Encode(Vector(axis));

    private static List<(string Field, string Code)> Errors(EmbeddingSeed seed) =>
        [.. Assert.IsType<ValidationError>(EmbeddingSeedImporter.Parse(seed).Error).Errors.Select(e => (e.Field, e.Code))];
}

/// <summary>Records replacements; <see cref="Imported"/> holds the hashes imported before.</summary>
internal sealed class FakeEmbeddingSeedRepository : IEmbeddingSeedRepository
{
    public HashSet<string> Imported { get; } = [];

    public List<(IReadOnlyList<ChunkVector> Chunks, IReadOnlyList<TopicVector> Topics, EmbeddingSeedImport Import)> Replacements { get; } = [];

    public Task<bool> WasImportedAsync(string fileHash, CancellationToken cancellationToken) =>
        Task.FromResult(Imported.Contains(fileHash));

    public Task ReplaceAllAsync(
        IReadOnlyList<ChunkVector> chunks, IReadOnlyList<TopicVector> topics, EmbeddingSeedImport import, CancellationToken cancellationToken)
    {
        Replacements.Add((chunks, topics, import));
        return Task.CompletedTask;
    }
}
