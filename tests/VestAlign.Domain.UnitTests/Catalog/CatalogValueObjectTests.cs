using VestAlign.Domain.Catalog;

namespace VestAlign.Domain.UnitTests.Catalog;

public sealed class CatalogValueObjectTests
{
    [Theory]
    [InlineData("V")]
    [InlineData("VBIAX")]
    public void TickerCreate_OneToFiveUpperCaseLetters_KeepsValue(string value)
    {
        Assert.Equal(value, Ticker.Create(value).Value.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("VBIAXX")]
    [InlineData("vti")]
    [InlineData("VT1")]
    [InlineData(" VTI")]
    public void TickerCreate_Invalid_FailsWithInvalid(string? value)
    {
        Assert.Equal(Ticker.Invalid, Ticker.Create(value).Error);
    }

    [Fact]
    public void VanguardFundIdCreate_FourDigits_KeepsLeadingZeros()
    {
        Assert.Equal("0033", VanguardFundId.Create("0033").Value.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("33")]
    [InlineData("00333")]
    [InlineData("00A3")]
    public void VanguardFundIdCreate_Invalid_FailsWithInvalid(string? value)
    {
        Assert.Equal(VanguardFundId.Invalid, VanguardFundId.Create(value).Error);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.03")]
    [InlineData("1.99")]
    public void ExpenseRatioCreate_FromZeroToBelowTwo_KeepsPercentAndDate(string percent)
    {
        var value = decimal.Parse(percent, System.Globalization.CultureInfo.InvariantCulture);

        var ratio = ExpenseRatio.Create(value, new DateOnly(2025, 12, 19)).Value;

        Assert.Equal((value, new DateOnly(2025, 12, 19)), (ratio.Percent, ratio.AsOf));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("2")]
    public void ExpenseRatioCreate_OutOfRange_FailsWithOutOfRange(string percent)
    {
        var value = decimal.Parse(percent, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(ExpenseRatio.OutOfRange, ExpenseRatio.Create(value, new DateOnly(2025, 12, 19)).Error);
    }

    [Fact]
    public void HttpsUrlCreate_AbsoluteHttps_KeepsUrlAndLowerCaseHost()
    {
        var url = HttpsUrl.Create("https://Personal1.Vanguard.com/pub/Pdf/sp33.pdf").Value;

        Assert.Equal("personal1.vanguard.com", url.Host);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/pub/Pdf/sp33.pdf")]
    [InlineData("http://personal1.vanguard.com/pub/Pdf/sp33.pdf")]
    [InlineData("ftp://personal1.vanguard.com/sp33.pdf")]
    [InlineData("https://user:secret@personal1.vanguard.com/sp33.pdf")]
    public void HttpsUrlCreate_NotAbsoluteHttps_FailsWithInvalid(string? value)
    {
        Assert.Equal(HttpsUrl.Invalid, HttpsUrl.Create(value).Error);
    }
}
