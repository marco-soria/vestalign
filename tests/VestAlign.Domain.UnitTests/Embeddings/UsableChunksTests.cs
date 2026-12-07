using System.Text;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Embeddings;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.UnitTests.Embeddings;

public sealed class UsableChunksTests
{
    private static readonly Ticker Vti = Ticker.Create("VTI").Value;
    private static readonly DocumentHash Current = DocumentHash.Of(Encoding.ASCII.GetBytes("current"));
    private static readonly DocumentHash Older = DocumentHash.Of(Encoding.ASCII.GetBytes("older"));

    [Fact]
    public void ChunkFingerprint_Of_IsFirst16HexOfSha256OfUtf8Text()
    {
        // SHA-256("abc") = ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad
        Assert.Equal("ba7816bf8f01cfea", ChunkFingerprint.Of("abc"));
        Assert.True(ChunkFingerprint.IsValid(ChunkFingerprint.Of("any text")));
        Assert.NotEqual(ChunkFingerprint.Of("Stock prices fall."), ChunkFingerprint.Of("Stock prices fall. "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ba7816bf8f01cfe")]
    [InlineData("ba7816bf8f01cfea0")]
    [InlineData("BA7816BF8F01CFEA")]
    [InlineData("ba7816bf8f01cfeg")]
    public void ChunkFingerprint_IsValid_RejectsOtherForms(string? value)
    {
        Assert.False(ChunkFingerprint.IsValid(value));
    }

    [Fact]
    public void Ids_SameIdAndFingerprint_Usable()
    {
        var chunk = Chunk(Current, 0, "Stock prices fall.");

        var usable = UsableChunks.Ids([chunk], [new StoredChunk(chunk.Id.ToString(), chunk.Fingerprint)]);

        Assert.Equal([chunk.Id.ToString()], usable);
    }

    [Fact]
    public void Ids_SameIdOtherFingerprint_NotUsable()
    {
        // Same document, but the chunk text changed (new normalization or cut rules).
        var rebuilt = Chunk(Current, 0, "Stock prices fall sharply.");

        var usable = UsableChunks.Ids([rebuilt], [new StoredChunk(rebuilt.Id.ToString(), ChunkFingerprint.Of("Stock prices fall."))]);

        Assert.Empty(usable);
    }

    [Fact]
    public void Ids_OtherDocumentHashPrefix_NotUsable()
    {
        var stale = Chunk(Older, 0, "Stock prices fall.");
        var rebuilt = Chunk(Current, 0, "Stock prices fall.");

        var usable = UsableChunks.Ids([rebuilt], [new StoredChunk(stale.Id.ToString(), stale.Fingerprint)]);

        Assert.Empty(usable);
    }

    [Fact]
    public void Ids_StoredChunkBeyondTheRebuiltOnes_NotUsable()
    {
        var rebuilt = Chunk(Current, 0, "One.");
        var extra = Chunk(Current, 1, "Two.");

        var usable = UsableChunks.Ids([rebuilt],
            [new StoredChunk(rebuilt.Id.ToString(), rebuilt.Fingerprint), new StoredChunk(extra.Id.ToString(), extra.Fingerprint)]);

        Assert.Equal([rebuilt.Id.ToString()], usable);
    }

    private static Chunk Chunk(DocumentHash hash, int index, string text) =>
        new(ChunkId.For(Vti, hash, SectionKind.PrincipalRisks, index), text);
}
