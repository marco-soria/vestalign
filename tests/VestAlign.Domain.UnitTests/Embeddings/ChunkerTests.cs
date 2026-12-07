using System.Text;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Embeddings;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.UnitTests.Embeddings;

public sealed class ChunkerTests
{
    private static readonly Ticker Vti = Ticker.Create("VTI").Value;
    private static readonly DocumentHash Hash = DocumentHash.Of(Encoding.ASCII.GetBytes("synthetic prospectus"));

    [Fact]
    public void Chunk_SyntheticSections_YieldsGoldenBoundariesAndIds()
    {
        var policy = new ChunkingPolicy(9, [SectionKind.InvestmentObjective, SectionKind.PrincipalRisks], 60);
        var sections = new Dictionary<SectionKind, string>
        {
            [SectionKind.PrincipalRisks] =
                "Stock market risk: prices fall.\r\nThey can fall sharply.\r\n\r\nCredit risk is low.\n\n" +
                "Interest rate risk: bond prices fall when rates rise. Longer bonds fall more. Short bonds fall less.",
            [SectionKind.InvestmentObjective] = "The fund seeks to track the\nwhole market.\n\nIt holds stocks.",
            [SectionKind.Performance] = "Not part of the policy.",
        };

        var chunks = Chunker.Chunk(policy, Vti, Hash, sections);

        var prefix = Hash.Prefix;
        Assert.Equal(
        [
            ($"VTI:{prefix}:InvestmentObjective:0", "The fund seeks to track the whole market.\n\nIt holds stocks."),
            ($"VTI:{prefix}:PrincipalRisks:0", "Stock market risk: prices fall. They can fall sharply."),
            ($"VTI:{prefix}:PrincipalRisks:1", "Credit risk is low."),
            ($"VTI:{prefix}:PrincipalRisks:2", "Interest rate risk: bond prices fall when rates rise."),
            ($"VTI:{prefix}:PrincipalRisks:3", "Longer bonds fall more. Short bonds fall less."),
        ], chunks.Select(c => (c.Id.ToString(), c.Text)));
    }

    [Fact]
    public void Chunk_SameInput_SameChunks()
    {
        var sections = new Dictionary<SectionKind, string> { [SectionKind.PrincipalRisks] = Sentences(80) };

        var first = Chunker.Chunk(ChunkingPolicies.V1, Vti, Hash, sections);
        var second = Chunker.Chunk(ChunkingPolicies.V1, Vti, Hash, sections);

        Assert.Equal(first, second);
        Assert.True(first.Count > 1);
        Assert.All(first, c => Assert.InRange(c.Text.Length, 1, ChunkingPolicies.V1.MaxChunkLength));
    }

    [Fact]
    public void Chunk_LongParagraph_CutsAtSentenceEnds()
    {
        var sections = new Dictionary<SectionKind, string> { [SectionKind.PrincipalRisks] = Sentences(80) };

        var chunks = Chunker.Chunk(ChunkingPolicies.V1, Vti, Hash, sections);

        Assert.All(chunks, c => Assert.EndsWith(".", c.Text, StringComparison.Ordinal));
        Assert.Equal(Sentences(80), string.Join(' ', chunks.Select(c => c.Text)));
    }

    [Fact]
    public void Chunk_LongSentence_CutsAtSpaces()
    {
        var sentence = string.Join(' ', Enumerable.Repeat("word", 300)) + ".";
        var sections = new Dictionary<SectionKind, string> { [SectionKind.PrincipalRisks] = sentence };

        var chunks = Chunker.Chunk(ChunkingPolicies.V1, Vti, Hash, sections);

        Assert.Equal(2, chunks.Count);
        Assert.Equal(999, chunks[0].Text.Length);
        Assert.Equal(sentence, chunks[0].Text + " " + chunks[1].Text);
    }

    [Fact]
    public void Chunk_LongToken_CutsEveryMaxCharacters()
    {
        var token = new string('x', 2_500);
        var sections = new Dictionary<SectionKind, string> { [SectionKind.PrincipalRisks] = token };

        var chunks = Chunker.Chunk(ChunkingPolicies.V1, Vti, Hash, sections);

        Assert.Equal([1_000, 1_000, 500], chunks.Select(c => c.Text.Length));
    }

    [Fact]
    public void Chunk_LongTokenWithSurrogatePairAtCut_NeverSplitsThePair()
    {
        var policy = new ChunkingPolicy(9, [SectionKind.PrincipalRisks], 4);
        var sections = new Dictionary<SectionKind, string> { [SectionKind.PrincipalRisks] = "abc\U0001F600def" };

        var chunks = Chunker.Chunk(policy, Vti, Hash, sections);

        Assert.Equal(["abc", "\U0001F600de", "f"], chunks.Select(c => c.Text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n\n \r\n ")]
    public void Chunk_EmptySection_YieldsNoChunks(string text)
    {
        var sections = new Dictionary<SectionKind, string> { [SectionKind.PrincipalRisks] = text };

        Assert.Empty(Chunker.Chunk(ChunkingPolicies.V1, Vti, Hash, sections));
    }

    [Fact]
    public void ChunkingPolicies_V1_IsTheBriefsPolicy()
    {
        Assert.Equal(1, ChunkingPolicies.V1.Version);
        Assert.Equal(
            [SectionKind.InvestmentObjective, SectionKind.PrincipalInvestmentStrategies, SectionKind.PrincipalRisks],
            ChunkingPolicies.V1.Sections);
        Assert.Equal(1_000, ChunkingPolicies.V1.MaxChunkLength);
        Assert.Same(ChunkingPolicies.V1, ChunkingPolicies.Find(1));
        Assert.Null(ChunkingPolicies.Find(2));
    }

    private static string Sentences(int count) =>
        string.Join(' ', Enumerable.Range(1, count).Select(i => $"Sentence number {i} describes one synthetic risk."));
}
