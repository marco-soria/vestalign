using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Exploration;
using VestAlign.Application.Features.Recommendations;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Application.UnitTests.Features.Catalog;
using VestAlign.Domain.Assessments;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Prospectuses;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.UnitTests.Features.Exploration;

/// <summary>Serves a fixed set; records invalidations in a shared journal (to check the order against saves).</summary>
internal sealed class FakeUsableChunkCache(List<string>? journal = null) : IUsableChunkCache
{
    public UsableChunkSet Set { get; set; } = new("synthetic-embed:v1", []);

    public int Invalidations { get; private set; }

    public ValueTask<UsableChunkSet> GetAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Set);

    public ValueTask InvalidateAsync(CancellationToken cancellationToken)
    {
        Invalidations++;
        journal?.Add("invalidate");
        return ValueTask.CompletedTask;
    }
}

/// <summary>Returns <see cref="Result"/> and records the chunk ids it was asked about.</summary>
internal sealed class FakeExplorationQueries : IExplorationQueries
{
    public IReadOnlyList<SemanticMatch> Result { get; set; } = [];

    public (IReadOnlyCollection<string> Source, IReadOnlyCollection<string> Candidates, int Take)? Similar { get; private set; }

    public (string Code, IReadOnlyCollection<string> Candidates, int Take)? Topic { get; private set; }

    public Task<IReadOnlyList<SemanticMatch>> SimilarAsync(
        IReadOnlyCollection<string> sourceChunkIds, IReadOnlyCollection<string> candidateChunkIds, int take, CancellationToken cancellationToken)
    {
        Similar = (sourceChunkIds, candidateChunkIds, take);
        return Task.FromResult(Result);
    }

    public Task<IReadOnlyList<SemanticMatch>> TopicAsync(
        string topicCode, IReadOnlyCollection<string> candidateChunkIds, int take, CancellationToken cancellationToken)
    {
        Topic = (topicCode, candidateChunkIds, take);
        return Task.FromResult(Result);
    }
}

internal sealed class FakeRecommendationReads : IRecommendationReadService
{
    public RecommendationResponse? Recommendation { get; set; }

    public Task<RecommendationResponse?> GetAsync(AssessmentId assessmentId, CancellationToken cancellationToken) =>
        Task.FromResult(Recommendation?.AssessmentId == assessmentId.Value ? Recommendation : null);
}

/// <summary>Builds snapshots: primary VBIAX, shortlist VOO and VTV; outcomes as given (ticker, eligible).</summary>
internal static class ExplorationData
{
    public static readonly Guid AssessmentId = Guid.NewGuid();

    public static RecommendationResponse Recommendation(params (string Ticker, bool Eligible)[] outcomes) => new(
        Guid.NewGuid(), AssessmentId, DateTimeOffset.UnixEpoch,
        new RecommendationProfile(ProfileLevel.Balanced, HorizonBand.Y6_10, 4, 60m), 2026, new PolicyVersions(1, 1), 1,
        Manifests.First, Ranked("VBIAX"), [Ranked("VOO"), Ranked("VTV")], [],
        new RecommendationCounts(outcomes.Length, outcomes.Count(o => o.Eligible), 0),
        [.. outcomes.Select(o => new InstrumentOutcome(o.Ticker, o.Eligible, []))], "attribution", "disclaimer",
        new NarrativeResponse(1, [], null));

    public static RankedInstrument Ranked(string ticker) => new(
        new InstrumentSnapshot(ticker, $"Snapshot name of {ticker}", default, default, "Category", 3, 0.05m, Manifests.First,
            default, 5, 60m, null, null), []);

    public static InstrumentDetail Active(string ticker) =>
        InstrumentDetail.From(Instrument.Create(Ticker.Create(ticker).Value, Manifests.Attributes(Manifests.Entry(ticker)), Manifests.First));

    public static UsableChunk Chunk(string ticker, int index, string text = "Synthetic chunk text.") =>
        new($"{ticker}:0123456789ab:PrincipalRisks:{index}", ticker, SectionKind.PrincipalRisks, text);
}
