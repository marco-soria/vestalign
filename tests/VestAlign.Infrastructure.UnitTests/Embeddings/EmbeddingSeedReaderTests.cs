using System.Text;
using System.Text.Json;
using VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;
using VestAlign.Infrastructure.Embeddings;

namespace VestAlign.Infrastructure.UnitTests.Embeddings;

public sealed class EmbeddingSeedReaderTests
{
    private const string Header =
        "\"header\":{\"model\":\"nomic-embed-text:v1.5\",\"modelDigest\":\"dd\",\"dimension\":768,\"chunkingPolicyVersion\":1," +
        "\"riskTopicsVersion\":1,\"createdAt\":\"2026-12-07T10:00:00+00:00\",\"catalogSnapshotDate\":\"2026-12-05\"}";

    [Fact]
    public void Read_ValidSeed_ReadsEveryField()
    {
        var seed = Read($$"""{{{Header}},"chunks":[{"id":"VTI:0123456789ab:PrincipalRisks:0","fingerprint":"0123456789abcdef","vector":"AAAA"}],"topics":[{"code":"Credit","vector":"BBBB"}]}""");

        Assert.Equal(
            new EmbeddingSeedHeader("nomic-embed-text:v1.5", "dd", 768, 1, 1,
                new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero), new DateOnly(2026, 12, 5)),
            seed.Header);
        Assert.Equal(new SeedChunk("VTI:0123456789ab:PrincipalRisks:0", "0123456789abcdef", "AAAA"), Assert.Single(seed.Chunks));
        Assert.Equal(new SeedTopic("Credit", "BBBB"), Assert.Single(seed.Topics));
    }

    [Theory]
    [InlineData("""{HEADER,"chunks":[],"topics":[],"text":"no"}""")]
    [InlineData("""{HEADER,"chunks":[{"id":"x","fingerprint":"0123456789abcdef","vector":"AAAA","text":"no"}],"topics":[]}""")]
    [InlineData("""{HEADER,"chunks":[]}""")]
    [InlineData("""{HEADER,"chunks":[{"id":"x","fingerprint":null,"vector":"AAAA"}],"topics":[]}""")]
    [InlineData("""{HEADER,"Chunks":[],"topics":[]}""")]
    [InlineData("""{HEADER,"chunks":[{"id":"x","vector":"AAAA"}],"topics":[]}""")]
    public void Read_NotStrictlyTheFormat_Throws(string json)
    {
        Assert.ThrowsAny<JsonException>(() => Read(json.Replace("HEADER", Header, StringComparison.Ordinal)));
    }

    [Fact]
    public void Read_DimensionAsString_Throws()
    {
        Assert.ThrowsAny<JsonException>(() =>
            Read("{" + Header.Replace("768", "\"768\"", StringComparison.Ordinal) + ""","chunks":[],"topics":[]}"""));
    }

    [Fact]
    public void Write_ThenRead_RoundTrips()
    {
        var seed = new EmbeddingSeed(
            new EmbeddingSeedHeader("m", "d", 768, 1, 1, DateTimeOffset.UnixEpoch, new DateOnly(2026, 12, 5)),
            [new SeedChunk("VTI:0123456789ab:PrincipalRisks:0", "0123456789abcdef", "AAAA")],
            [new SeedTopic("Credit", "BBBB")]);

        var copy = Read(JsonSerializer.Serialize(seed, EmbeddingSeedReader.Options));

        Assert.Equal((seed.Header, seed.Chunks[0], seed.Topics[0]), (copy.Header, copy.Chunks[0], copy.Topics[0]));
    }

    private static EmbeddingSeed Read(string json) => EmbeddingSeedReader.Read(new MemoryStream(Encoding.UTF8.GetBytes(json)));
}
