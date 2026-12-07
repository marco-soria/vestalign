using System.Text;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Embeddings;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Domain.UnitTests.Embeddings;

public sealed class EmbeddingValueObjectTests
{
    private static readonly string Digest = new('a', 64);

    [Fact]
    public void ChunkId_FormatThenParse_RoundTrips()
    {
        var hash = DocumentHash.Of(Encoding.ASCII.GetBytes("doc"));
        var id = ChunkId.For(Ticker.Create("BND").Value, hash, SectionKind.PrincipalRisks, 12);

        var parsed = ChunkId.Parse(id.ToString());

        Assert.True(parsed.IsSuccess);
        Assert.Equal($"BND:{hash.Prefix}:PrincipalRisks:12", parsed.Value.ToString());
        Assert.Equal((id.Ticker, id.HashPrefix, id.Section, id.Index),
            (parsed.Value.Ticker, parsed.Value.HashPrefix, parsed.Value.Section, parsed.Value.Index));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("VTI:0123456789ab:PrincipalRisks")]
    [InlineData("VTI:0123456789ab:PrincipalRisks:0:1")]
    [InlineData("vti:0123456789ab:PrincipalRisks:0")]
    [InlineData("VTI:0123456789AB:PrincipalRisks:0")]
    [InlineData("VTI:0123456789a:PrincipalRisks:0")]
    [InlineData("VTI:0123456789ab:principalRisks:0")]
    [InlineData("VTI:0123456789ab:4:0")]
    [InlineData("VTI:0123456789ab:Unknown:0")]
    [InlineData("VTI:0123456789ab:PrincipalRisks:-1")]
    [InlineData("VTI:0123456789ab:PrincipalRisks:01")]
    [InlineData("VTI:0123456789ab:PrincipalRisks:+1")]
    [InlineData("VTI:0123456789ab:PrincipalRisks: 1")]
    public void ChunkId_Parse_NonCanonical_IsInvalid(string? value)
    {
        Assert.Equal(ChunkId.Invalid, ChunkId.Parse(value).Error);
    }

    [Fact]
    public void RiskTopics_V1_HasTheEightTopicsWithUniqueCodesAndText()
    {
        var topics = RiskTopics.V1.Topics;

        Assert.Equal(1, RiskTopics.V1.Version);
        Assert.Equal(
            ["InterestRate", "Credit", "Inflation", "Currency", "EmergingMarkets", "Concentration", "StockMarketDeclines", "Liquidity"],
            topics.Select(t => t.Code));
        Assert.All(topics, t =>
        {
            Assert.False(string.IsNullOrWhiteSpace(t.Label));
            Assert.False(string.IsNullOrWhiteSpace(t.QueryText));
        });
        Assert.Equal(topics.Count, topics.Select(t => t.Label).Distinct().Count());
        Assert.Same(RiskTopics.V1, RiskTopics.Find(1));
        Assert.Null(RiskTopics.Find(0));
    }

    [Fact]
    public void EmbeddingModelInfo_Create_Valid_KeepsValues()
    {
        var model = EmbeddingModelInfo.Create("nomic-embed-text:v1.5", Digest, 768);

        Assert.True(model.IsSuccess);
        Assert.Equal(("nomic-embed-text:v1.5", Digest, 768), (model.Value.Name, model.Value.Digest, model.Value.Dimension));
    }

    [Theory]
    [InlineData(null, "a", 768)]
    [InlineData(" ", "a", 768)]
    [InlineData(" model", "a", 768)]
    [InlineData("model", "short", 768)]
    [InlineData("model", "upper", 768)]
    [InlineData("model", "a", 0)]
    public void EmbeddingModelInfo_Create_Invalid_ReturnsError(string? name, string digestKind, int dimension)
    {
        var digest = digestKind switch
        {
            "short" => new string('a', 63),
            "upper" => new string('A', 64),
            _ => Digest,
        };

        Assert.Equal(EmbeddingModelInfo.Invalid, EmbeddingModelInfo.Create(name, digest, dimension).Error);
    }
}
