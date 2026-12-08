using VestAlign.Domain.Assessments;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Prospectuses;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.Users;

namespace VestAlign.Domain.UnitTests.Recommendations;

public sealed class RecommendationCitationTests
{
    private static readonly Guid DocumentId = Guid.CreateVersion7();

    [Fact]
    public void Cite_BalancedGoldenCase_PrimaryAndShortlistGetPolicySections()
    {
        var recommendation = GoldenRecommendationTests.Create(ProfileLevel.Balanced, HorizonBand.Y6_10);

        Assert.Equal(1, recommendation.CitationPolicyVersion);
        RankedInstrument[] recommended = [recommendation.Details.Primary!, .. recommendation.Details.Shortlist];
        Assert.Equal(6, recommended.Length);
        Assert.All(recommended, r =>
        {
            Assert.Equal([Citation.ProspectusNotIngested, Citation.ProspectusNotIngested], r.Citations!.Select(c => c.Status));
            Assert.Equal($"https://example.test/{r.Instrument.Ticker}.pdf", r.Citations![0].SummaryProspectusUrl);
        });
    }

    [Fact]
    public void Cite_CapturedDocument_CitesItsSections()
    {
        var draft = Evaluate([TestSnapshots.Create("AAA", equityShare: 60m, prospectus: DocumentId), TestSnapshots.Create("BBB")]);
        var document = new CitedDocument(
            new CitationDocument(DocumentId, "0123456789ab", DateTimeOffset.UnixEpoch, 3, "Uploaded"),
            new Dictionary<SectionKind, string> { [SectionKind.InvestmentObjective] = "Growth." });

        var recommendation = draft.Cite(CitationPolicies.V1, new Dictionary<Guid, CitedDocument> { [DocumentId] = document }, Urls("AAA", "BBB"));

        Assert.Equal(["AAA", "BBB"], draft.Recommended.Select(i => i.Ticker));
        Assert.Equal([Citation.Included, Citation.SectionMissing], recommendation.Details.Primary!.Citations!.Select(c => c.Status));
        Assert.Equal(
            [Citation.ProspectusNotIngested, Citation.ProspectusNotIngested],
            recommendation.Details.Shortlist[0].Citations!.Select(c => c.Status));
    }

    [Fact]
    public void Cite_CapturedDocumentNotRead_Throws()
    {
        var draft = Evaluate([TestSnapshots.Create("AAA", equityShare: 60m, prospectus: DocumentId)]);

        Assert.Throws<InvalidOperationException>(() => draft.Cite(CitationPolicies.V1, new Dictionary<Guid, CitedDocument>(), Urls("AAA")));
    }

    private static RecommendationDraft Evaluate(IReadOnlyCollection<InstrumentSnapshot> instruments) => Recommendation.Evaluate(
        new UserId(Guid.CreateVersion7()), AssessmentId.New(), 1, new RecommendationProfile(ProfileLevel.Balanced, HorizonBand.Y6_10, 4, 60m),
        CatalogPolicies.V1, new DateOnly(2026, 12, 5), 2026, instruments, 0, DateTimeOffset.UnixEpoch, 1);

    private static Dictionary<string, string> Urls(params string[] tickers) =>
        tickers.ToDictionary(t => t, t => $"https://example.test/{t}.pdf", StringComparer.Ordinal);
}
