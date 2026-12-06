using VestAlign.Domain.Suitability;

namespace VestAlign.Domain.UnitTests.Suitability;

public sealed class ValueObjectTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(55)]
    [InlineData(100)]
    public void RiskScoreCreate_InRange_KeepsValue(int value)
    {
        Assert.Equal(value, RiskScore.Create(value).Value.Value);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void RiskScoreCreate_OutOfRange_FailsWithOutOfRange(int value)
    {
        Assert.Equal(RiskScore.OutOfRange, RiskScore.Create(value).Error);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void RiskLevelCreate_InRange_KeepsValue(int value)
    {
        Assert.Equal(value, RiskLevel.Create(value).Value.Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void RiskLevelCreate_OutOfRange_FailsWithOutOfRange(int value)
    {
        Assert.Equal(RiskLevel.OutOfRange, RiskLevel.Create(value).Error);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("62.5")]
    [InlineData("100")]
    public void EquityShareCreate_InRange_KeepsPercent(string percent)
    {
        var value = decimal.Parse(percent, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(value, EquityShare.Create(value).Value.Percent);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("100.01")]
    public void EquityShareCreate_OutOfRange_FailsWithOutOfRange(string percent)
    {
        var value = decimal.Parse(percent, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(EquityShare.OutOfRange, EquityShare.Create(value).Error);
    }

    [Theory]
    [InlineData("C1_HORIZON")]
    [InlineData("A")]
    [InlineData("Y11_20")]
    public void CodesCreate_ValidValue_KeepsValueAndCompareByValue(string value)
    {
        Assert.Equal(value, QuestionCode.Create(value).Value.Value);
        Assert.Equal(OptionCode.Create(value).Value, OptionCode.Create(value).Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("c1_horizon")]
    [InlineData("1A")]
    [InlineData("_A")]
    [InlineData("A-B")]
    [InlineData("A B")]
    public void CodesCreate_InvalidValue_FailsWithInvalid(string? value)
    {
        Assert.Equal(QuestionCode.Invalid, QuestionCode.Create(value).Error);
        Assert.Equal(OptionCode.Invalid, OptionCode.Create(value).Error);
    }

    [Fact]
    public void CodesCreate_LongerThan64_Fails()
    {
        Assert.True(QuestionCode.Create(new string('A', 65)).IsFailure);
        Assert.True(QuestionCode.Create(new string('A', 64)).IsSuccess);
    }

    [Theory]
    [InlineData(HorizonBand.LT1, 0, 0)]
    [InlineData(HorizonBand.Y1_2, 1, 2)]
    [InlineData(HorizonBand.Y3_5, 3, 5)]
    [InlineData(HorizonBand.Y6_10, 6, 10)]
    [InlineData(HorizonBand.Y11_20, 11, 20)]
    [InlineData(HorizonBand.GT20, 21, null)]
    public void HorizonBand_Bounds_MatchBrief(HorizonBand band, int lower, int? upper)
    {
        Assert.Equal((lower, upper), (band.LowerBoundYears, band.UpperBoundYears));
    }

    [Fact]
    public void ProfileLevel_Order_IsConservativeToAggressiveGrowth()
    {
        Assert.Equal(
            [ProfileLevel.Conservative, ProfileLevel.Moderate, ProfileLevel.Balanced, ProfileLevel.AggressiveGrowth],
            Enum.GetValues<ProfileLevel>().Order());
        Assert.Equal(1, (int)ProfileLevel.Conservative);
        Assert.Equal(4, (int)ProfileLevel.AggressiveGrowth);
    }
}
