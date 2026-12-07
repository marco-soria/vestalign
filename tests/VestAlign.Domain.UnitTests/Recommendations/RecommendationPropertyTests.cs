using VestAlign.Domain.Suitability;

namespace VestAlign.Domain.UnitTests.Recommendations;

/// <summary>Invariants of eligibility and ranking over every profile, band and evaluation year 2024–2050 on the seed.</summary>
public sealed class RecommendationPropertyTests
{
    public static TheoryData<ProfileLevel, HorizonBand> Combinations()
    {
        var data = new TheoryData<ProfileLevel, HorizonBand>();
        foreach (var level in Enum.GetValues<ProfileLevel>())
        {
            foreach (var band in Enum.GetValues<HorizonBand>())
            {
                data.Add(level, band);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Combinations))]
    public void Create_AnyProfileBandAndYear_HoldsInvariants(ProfileLevel level, HorizonBand band)
    {
        for (var year = 2024; year <= 2050; year++)
        {
            var recommendation = GoldenRecommendationTests.Create(level, band, year);
            var details = recommendation.Details;
            var eligible = details.Outcomes.Where(o => o.Eligible).Select(o => o.Ticker).ToHashSet();
            var shortlist = details.Shortlist.Select(s => s.Instrument.Ticker).ToList();

            Assert.All(GoldenRecommendationTests.Recommended(recommendation), ticker => Assert.Contains(ticker, eligible));
            Assert.DoesNotContain(recommendation.PrimaryTicker, shortlist);
            Assert.InRange(shortlist.Count, 0, 5);
            Assert.Equal(shortlist.Count, details.Shortlist.Select(s => s.Instrument.VanguardCategory).Distinct().Count());
            Assert.Equal(eligible.Count, details.Counts.Eligible);

            var again = GoldenRecommendationTests.Create(level, band, year);
            Assert.Equal(recommendation.PrimaryTicker, again.PrimaryTicker);
            Assert.Equal(shortlist, again.Details.Shortlist.Select(s => s.Instrument.Ticker));
            Assert.Equal(details.Outcomes.SelectMany(o => o.Reasons), again.Details.Outcomes.SelectMany(o => o.Reasons));
        }
    }
}
