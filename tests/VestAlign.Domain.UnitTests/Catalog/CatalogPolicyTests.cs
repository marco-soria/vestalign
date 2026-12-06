using VestAlign.Domain.Catalog;

namespace VestAlign.Domain.UnitTests.Catalog;

public sealed class CatalogPolicyTests
{
    [Theory]
    [InlineData(HorizonClass.Cash, 0)]
    [InlineData(HorizonClass.ShortTermBond, 1)]
    [InlineData(HorizonClass.CoreBond, 3)]
    [InlineData(HorizonClass.ConservativeAllocation, 3)]
    [InlineData(HorizonClass.LongTermBond, 5)]
    [InlineData(HorizonClass.ModerateAllocation, 5)]
    [InlineData(HorizonClass.BroadEquity, 5)]
    [InlineData(HorizonClass.TargetDate, null)]
    [InlineData(HorizonClass.ConcentratedEquity, 7)]
    public void V1MinimumHorizonYears_EachClass_MatchesBaseline(HorizonClass horizonClass, int? years)
    {
        Assert.Equal(years, CatalogPolicies.V1.MinimumHorizonYears(horizonClass));
    }

    [Fact]
    public void V1_IsVersionOneAndCurrent()
    {
        Assert.Equal(1, CatalogPolicies.V1.Version);
        Assert.Same(CatalogPolicies.V1, CatalogPolicies.Current);
    }

    [Fact]
    public void Constructor_ClassMissing_Throws()
    {
        Assert.Throws<ArgumentException>(() => new CatalogPolicy(2, new Dictionary<HorizonClass, int?> { [HorizonClass.Cash] = 0 }));
    }
}
