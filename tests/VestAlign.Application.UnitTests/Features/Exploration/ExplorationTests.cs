using VestAlign.Application.Features.Exploration;
using VestAlign.Application.Features.Exploration.GetRiskTopicMatches;
using VestAlign.Application.Features.Exploration.GetRiskTopics;
using VestAlign.Application.Features.Exploration.GetSimilarInstruments;
using VestAlign.Application.UnitTests.Features.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Embeddings;
using static VestAlign.Application.UnitTests.Features.Exploration.ExplorationData;

namespace VestAlign.Application.UnitTests.Features.Exploration;

public sealed class ExplorationTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly FakeRecommendationReads _recommendations = new();
    private readonly FakeCatalogCache _catalog = new();
    private readonly FakeUsableChunkCache _chunks = new();
    private readonly FakeExplorationQueries _queries = new();

    public ExplorationTests()
    {
        _recommendations.Recommendation = Recommendation(("VBIAX", true), ("VOO", true), ("VTV", true), ("VUG", true), ("VGT", false));
        _catalog.Active.AddRange([Active("VBIAX"), Active("VOO"), Active("VTV"), Active("VUG"), Active("VGT")]);
        _chunks.Set = new("synthetic-embed:v1", [Chunk("VBIAX", 0), Chunk("VOO", 0), Chunk("VOO", 1), Chunk("VUG", 0), Chunk("VGT", 0)]);
    }

    [Theory]
    [InlineData("VBIAX", ExplorationRole.Primary)]
    [InlineData("VTV", ExplorationRole.Shortlist)]
    [InlineData("VUG", ExplorationRole.None)]
    public void RoleOf_Snapshot_MapsPrimaryShortlistAndNone(string ticker, ExplorationRole expected)
    {
        Assert.Equal(expected, Scope().RoleOf(ticker));
    }

    [Fact]
    public void Candidates_IneligibleInactiveAndExcluded_AreLeftOut()
    {
        _catalog.Active.RemoveAll(i => i.Ticker == "VUG");

        Assert.Equal(["VOO", "VTV"], Scope().Candidates(excluded: "VBIAX"));
    }

    [Fact]
    public void Items_MatchesInQueryOrder_RanksFromOneWithRolesAndCitationCutExcerpt()
    {
        var longText = string.Join(' ', Enumerable.Range(1, 60).Select(n => $"Sentence {n} about risk."));
        _chunks.Set = new("m", [Chunk("VUG", 0, longText), Chunk("VOO", 0)]);

        var items = Scope().Items([new("VUG", Chunk("VUG", 0).Id), new("VOO", Chunk("VOO", 0).Id)]);

        Assert.Equal([("VUG", 1, ExplorationRole.None), ("VOO", 2, ExplorationRole.Shortlist)], items.Select(i => (i.Ticker, i.Rank, i.Role)));
        Assert.Equal(ExcerptBuilder.Build(longText, 500, 200).Text, items[0].Match.Excerpt);
        Assert.EndsWith(ExcerptBuilder.Ellipsis, items[0].Match.Excerpt, StringComparison.Ordinal);
        Assert.InRange(items[0].Match.Excerpt.Length, 1, 501);
    }

    [Fact]
    public async Task Similar_Primary_QueriesEligibleActiveCandidatesWithoutTheSourceAndCountsThoseWithoutChunks()
    {
        _queries.Result = [new("VUG", Chunk("VUG", 0).Id), new("VOO", Chunk("VOO", 1).Id)];

        var result = await Similar().Handle(new GetSimilarInstrumentsQuery(AssessmentId, "VBIAX"), _ct);

        var (source, candidates, take) = _queries.Similar!.Value;
        Assert.Equal([Chunk("VBIAX", 0).Id], source);
        Assert.Equal([Chunk("VOO", 0).Id, Chunk("VOO", 1).Id, Chunk("VUG", 0).Id], candidates);
        Assert.Equal(3, take);
        Assert.True(result.Value.SourceHasCurrentEmbeddings);
        Assert.Equal(1, result.Value.ExcludedWithoutCurrentEmbeddings); // VTV
        Assert.Equal(["VUG", "VOO"], result.Value.Items.Select(i => i.Ticker));
        Assert.Equal(("synthetic-embed:v1", 1, 1, Citation.Attribution), (result.Value.Model, result.Value.ChunkingPolicyVersion,
            result.Value.RiskTopicsVersion, result.Value.Attribution));
    }

    [Fact]
    public async Task Similar_SourceWithoutUsableChunks_NoQueryNoItemsAndFlagFalse()
    {
        var result = await Similar().Handle(new GetSimilarInstrumentsQuery(AssessmentId, "VTV"), _ct);

        Assert.Null(_queries.Similar);
        Assert.False(result.Value.SourceHasCurrentEmbeddings);
        Assert.Empty(result.Value.Items);
    }

    [Fact]
    public async Task Similar_SourceDeactivatedSinceTheRecommendation_StillWorksWithTheSnapshotName()
    {
        _catalog.Active.RemoveAll(i => i.Ticker == "VBIAX");

        var result = await Similar().Handle(new GetSimilarInstrumentsQuery(AssessmentId, "VBIAX"), _ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(new ExplorationSource("VBIAX", "Snapshot name of VBIAX", ExplorationRole.Primary), result.Value.Source);
    }

    [Theory]
    [InlineData("VUG")]
    [InlineData("vbiax")]
    [InlineData("NOPE")]
    public async Task Similar_TickerNotPrimaryOrShortlist_ReturnsInstrumentNotRecommended(string ticker)
    {
        var result = await Similar().Handle(new GetSimilarInstrumentsQuery(AssessmentId, ticker), _ct);

        Assert.Equal(ExplorationErrors.InstrumentNotRecommended, result.Error);
    }

    [Fact]
    public async Task Similar_NoRecommendation_ReturnsRecommendationNotFound()
    {
        var result = await Similar().Handle(new GetSimilarInstrumentsQuery(Guid.NewGuid(), "VBIAX"), _ct);

        Assert.Equal(Domain.Recommendations.Recommendation.NotFound, result.Error);
    }

    [Fact]
    public async Task Topic_KnownCode_QueriesEveryEligibleActiveCandidateTopFive()
    {
        var result = await Topic().Handle(new GetRiskTopicMatchesQuery(AssessmentId, "InterestRate"), _ct);

        var (code, candidates, take) = _queries.Topic!.Value;
        Assert.Equal(("InterestRate", 5), (code, take));
        Assert.Equal([Chunk("VBIAX", 0).Id, Chunk("VOO", 0).Id, Chunk("VOO", 1).Id, Chunk("VUG", 0).Id], candidates);
        Assert.Equal(1, result.Value.ExcludedWithoutCurrentEmbeddings); // VTV
    }

    [Fact]
    public async Task Topic_UnknownCode_ReturnsRiskTopicNotFound()
    {
        var result = await Topic().Handle(new GetRiskTopicMatchesQuery(AssessmentId, "interestrate"), _ct);

        Assert.Equal(ExplorationErrors.RiskTopicNotFound, result.Error);
    }

    [Fact]
    public async Task RiskTopics_Current_ReturnsVersionAndCodesInListOrder()
    {
        var result = await new GetRiskTopicsQueryHandler().Handle(new GetRiskTopicsQuery(), _ct);

        Assert.Equal(RiskTopics.V1.Version, result.Value.Version);
        Assert.Equal(RiskTopics.V1.Topics.Select(t => t.Code), result.Value.Codes);
    }

    private ExplorationScope Scope() => new(_recommendations.Recommendation!, _catalog.Active, _chunks.Set);

    private GetSimilarInstrumentsQueryHandler Similar() => new(_recommendations, _catalog, _chunks, _queries);

    private GetRiskTopicMatchesQueryHandler Topic() => new(_recommendations, _catalog, _chunks, _queries);
}
