using VestAlign.Domain.Assessments;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;
using VestAlign.Domain.Users;
using static VestAlign.Domain.Recommendations.RecommendationReasonCodes;

namespace VestAlign.Domain.UnitTests.Recommendations;

/// <summary>
/// Golden ranking cases, copied from docs/planning-baseline.md section 5 (table under "Tests"): the 2026-12-05 seed,
/// evaluation year 2026. The expected values are binding: a rule change updates this table in the same PR, with a
/// decisions delta.
/// </summary>
public sealed class GoldenRecommendationTests
{
    public const int EvaluationYear = 2026;

    public static TheoryData<ProfileLevel, HorizonBand, string?, string[]> Cases => new()
    {
        { ProfileLevel.Conservative, HorizonBand.Y1_2, null, ["BSV", "VTIP", "VUSXX"] },
        { ProfileLevel.Conservative, HorizonBand.Y6_10, "VASIX", ["BND", "VGIT", "VTINX", "BSV", "VTIP"] },
        { ProfileLevel.Moderate, HorizonBand.Y3_5, "VSCGX", ["VTHRX", "VWINX", "BND", "VGIT", "VTINX"] },
        { ProfileLevel.Balanced, HorizonBand.Y6_10, "VBIAX", ["VOO", "VTV", "VUG", "VT", "VASGX"] },
        { ProfileLevel.AggressiveGrowth, HorizonBand.GT20, "VASGX", ["VEA", "VOO", "VTV", "VUG", "VT"] },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Create_GoldenCase_MatchesBaselineTable(ProfileLevel level, HorizonBand band, string? primary, string[] shortlist)
    {
        var recommendation = Create(level, band);

        Assert.Equal(primary, recommendation.PrimaryTicker);
        Assert.Equal(shortlist, recommendation.Details.Shortlist.Select(s => s.Instrument.Ticker));
        Assert.Equal(primary is null ? [NoPrimaryPick] : [], recommendation.Details.Notices);
        Assert.Equal(TestSnapshots.Seed.Count, recommendation.Details.Counts.Evaluated);
    }

    [Fact]
    public void Create_BalancedSixToTen_VbiaxBeatsVsmgxOnCost()
    {
        var recommendation = Create(ProfileLevel.Balanced, HorizonBand.Y6_10);

        Assert.Equal(
            [Reason.Of(EquityShareMatch, ("share", 60m), ("target", 60m)), Reason.Of(LowCost, ("expenseRatio", 0.07m))],
            recommendation.Details.Primary!.Reasons);
        Assert.Equal(Reason.Of(CategoryAlreadyRepresented), Outcome(recommendation, "VSMGX").Reasons[^1]);
    }

    [Fact]
    public void Create_EveryEligibleInstrumentNotRecommended_HasANotListedReason()
    {
        var recommendation = Create(ProfileLevel.AggressiveGrowth, HorizonBand.GT20);

        var recommended = Recommended(recommendation).ToHashSet();
        var unlisted = recommendation.Details.Outcomes.Where(o => o.Eligible && !recommended.Contains(o.Ticker)).ToList();
        Assert.NotEmpty(unlisted);
        Assert.All(unlisted, o => Assert.Contains(o.Reasons[^1].Code, (string[])[CategoryAlreadyRepresented, ShortlistFull]));
        Assert.Contains(unlisted, o => o.Reasons[^1].Code == ShortlistFull);
        Assert.All(recommendation.Details.Outcomes.Where(o => recommended.Contains(o.Ticker) || !o.Eligible), o => Assert.Equal(2, o.Reasons.Count));
    }

    [Fact]
    public void Create_RecordsVersionsYearSnapshotDateAndCounts()
    {
        var recommendation = Create(ProfileLevel.Moderate, HorizonBand.Y3_5, inactiveSkipped: 3);

        Assert.Equal((1, 1, EvaluationYear, new DateOnly(2026, 12, 5)), (
            recommendation.SuitabilityPolicyVersion, recommendation.CatalogPolicyVersion, recommendation.EvaluationYear,
            recommendation.CatalogSnapshotDate));
        Assert.Equal(
            new RecommendationCounts(TestSnapshots.Seed.Count, recommendation.Details.Outcomes.Count(o => o.Eligible), 3),
            recommendation.Details.Counts);
    }

    [Fact]
    public void All_ParameterNames_MatchEveryReasonTheGoldenCasesEmit()
    {
        var definitions = All.ToDictionary(d => d.Code, d => d.Parameters.Order(StringComparer.Ordinal).ToList(), StringComparer.Ordinal);
        var emitted = Cases
            .Select(c => Create(c.Data.Item1, c.Data.Item2))
            .SelectMany(r => r.Details.Outcomes.SelectMany(o => o.Reasons)
                .Concat(r.Details.Primary?.Reasons ?? [])
                .Concat(r.Details.Shortlist.SelectMany(s => s.Reasons)))
            .ToList();

        // An undeclared code fails the lookup.
        Assert.All(emitted, reason => Assert.Equal(definitions[reason.Code], reason.Parameters.Keys));
    }

    internal static Recommendation Create(ProfileLevel level, HorizonBand band, int year = EvaluationYear, int inactiveSkipped = 0)
    {
        var parameters = SuitabilityPolicies.V1.ParametersFor(level);
        var draft = Recommendation.Evaluate(
            new UserId(Guid.CreateVersion7()),
            AssessmentId.New(),
            1,
            new RecommendationProfile(level, band, parameters.MaxInstrumentRisk.Value, parameters.TargetEquityShare.Percent),
            CatalogPolicies.V1,
            new DateOnly(2026, 12, 5),
            year,
            TestSnapshots.Seed,
            inactiveSkipped,
            new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero),
            1);
        return draft.Cite(
            CitationPolicies.V1, new Dictionary<Guid, CitedDocument>(),
            TestSnapshots.Seed.ToDictionary(i => i.Ticker, i => $"https://example.test/{i.Ticker}.pdf"));
    }

    internal static IEnumerable<string> Recommended(Recommendation recommendation) =>
        recommendation.Details.Shortlist.Select(s => s.Instrument.Ticker)
            .Concat(recommendation.PrimaryTicker is { } primary ? [primary] : []);

    private static InstrumentOutcome Outcome(Recommendation recommendation, string ticker) =>
        recommendation.Details.Outcomes.Single(o => o.Ticker == ticker);
}
