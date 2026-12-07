using VestAlign.Domain.Catalog;
using VestAlign.Domain.Recommendations;
using static VestAlign.Domain.Recommendations.RecommendationReasonCodes;

namespace VestAlign.Domain.UnitTests.Recommendations;

public sealed class RankerTests
{
    [Fact]
    public void Rank_EquityShareClosestToTarget_IsPrimary()
    {
        var ranking = Ranker.Rank(
            [Allocation("VSCGX", 40m), Allocation("VSMGX", 60m), Allocation("VASGX", 80m)], maxRiskLevel: 4, targetEquityShare: 60m);

        Assert.Equal("VSMGX", ranking.Primary!.Instrument.Ticker);
        Assert.Equal(
            [Reason.Of(EquityShareMatch, ("share", 60m), ("target", 60m)), Reason.Of(LowCost, ("expenseRatio", 0.10m))],
            ranking.Primary.Reasons);
    }

    [Fact]
    public void Rank_EquityShareTie_LowerExpenseRatioWins()
    {
        var ranking = Ranker.Rank([Allocation("VSMGX", 60m, 0.10m), Allocation("VBIAX", 60m, 0.07m)], 4, 60m);

        Assert.Equal("VBIAX", ranking.Primary!.Instrument.Ticker);
    }

    [Fact]
    public void Rank_EquityShareAndCostTie_TickerWins()
    {
        var ranking = Ranker.Rank([Allocation("VSMGX", 40m), Allocation("VASGX", 80m)], 4, 60m);

        Assert.Equal("VASGX", ranking.Primary!.Instrument.Ticker);
    }

    [Fact]
    public void Rank_NoEquityShareAmongEligible_HasNoPrimary()
    {
        var ranking = Ranker.Rank([TestSnapshots.Create("VTI"), TestSnapshots.Create("BND", HorizonClass.CoreBond, risk: 2)], 4, 60m);

        Assert.Null(ranking.Primary);
        Assert.Equal(["VTI", "BND"], ranking.Shortlist.Select(s => s.Instrument.Ticker));
    }

    [Fact]
    public void Rank_NothingEligible_ReturnsEmptyRanking()
    {
        var ranking = Ranker.Rank([], 4, 60m);

        Assert.Null(ranking.Primary);
        Assert.Empty(ranking.Shortlist);
        Assert.Empty(ranking.NotListed);
    }

    [Fact]
    public void Rank_Shortlist_ConcentratedLastThenRiskDistanceCostTicker()
    {
        var ranking = Ranker.Rank(
            [
                TestSnapshots.Create("VGT", HorizonClass.ConcentratedEquity, risk: 4, expenseRatio: 0.01m),
                TestSnapshots.Create("BND", HorizonClass.CoreBond, risk: 2),
                TestSnapshots.Create("VUG", risk: 4, expenseRatio: 0.04m),
                TestSnapshots.Create("VTV", risk: 4, expenseRatio: 0.03m),
                TestSnapshots.Create("VOO", risk: 4, expenseRatio: 0.03m),
            ],
            maxRiskLevel: 4,
            targetEquityShare: 60m);

        Assert.Equal(["VOO", "VTV", "VUG", "BND", "VGT"], ranking.Shortlist.Select(s => s.Instrument.Ticker));
        Assert.Equal(
            [Reason.Of(Diversified), Reason.Of(RiskDistance, ("distance", 2)), Reason.Of(LowCost, ("expenseRatio", 0.03m))],
            ranking.Shortlist[3].Reasons);
        Assert.Equal(Concentrated, ranking.Shortlist[4].Reasons[0].Code);
    }

    [Fact]
    public void Rank_SameCategory_KeepsOnlyTheFirstAndRecordsTheSkip()
    {
        var ranking = Ranker.Rank(
            [TestSnapshots.Create("VOO", category: "Large Blend"), TestSnapshots.Create("VTI", category: "Large Blend", expenseRatio: 0.04m)], 4, 60m);

        Assert.Equal(["VOO"], ranking.Shortlist.Select(s => s.Instrument.Ticker));
        Assert.Equal(Reason.Of(CategoryAlreadyRepresented), ranking.NotListed["VTI"]);
    }

    [Fact]
    public void Rank_MoreThanFiveCategories_CutsTheRestWithShortlistFull()
    {
        var ranking = Ranker.Rank([.. "ABCDEFG".Select(c => TestSnapshots.Create("V" + c))], 4, 60m);

        Assert.Equal(["VA", "VB", "VC", "VD", "VE"], ranking.Shortlist.Select(s => s.Instrument.Ticker));
        Assert.Equal(Reason.Of(ShortlistFull), ranking.NotListed["VF"]);
        Assert.Equal(Reason.Of(ShortlistFull), ranking.NotListed["VG"]);
    }

    [Fact]
    public void Rank_FewerThanFiveEligible_ListsAllButThePrimary()
    {
        var ranking = Ranker.Rank([Allocation("VBIAX", 60m), TestSnapshots.Create("VOO"), TestSnapshots.Create("BND", HorizonClass.CoreBond, risk: 2)], 4, 60m);

        Assert.Equal("VBIAX", ranking.Primary!.Instrument.Ticker);
        Assert.Equal(["VOO", "BND"], ranking.Shortlist.Select(s => s.Instrument.Ticker));
        Assert.Empty(ranking.NotListed);
    }

    [Fact]
    public void Rank_PrimaryCategory_DoesNotBlockTheShortlist()
    {
        var ranking = Ranker.Rank([Allocation("VBIAX", 60m, 0.07m), Allocation("VSMGX", 60m, 0.10m)], 4, 60m);

        Assert.Equal("VBIAX", ranking.Primary!.Instrument.Ticker);
        Assert.Equal(["VSMGX"], ranking.Shortlist.Select(s => s.Instrument.Ticker));
    }

    private static InstrumentSnapshot Allocation(string ticker, decimal share, decimal expenseRatio = 0.10m) =>
        TestSnapshots.Create(ticker, HorizonClass.ModerateAllocation, risk: 3, expenseRatio: expenseRatio, category: "Moderate Allocation", equityShare: share);
}
