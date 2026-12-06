using VestAlign.Domain.Common;

namespace VestAlign.Domain.UnitTests.Common;

public sealed class DisclaimerTests
{
    [Fact]
    public void Text_Always_IsTheBaselineSentenceWordForWord()
    {
        Assert.Equal(
            "VestAlign is an educational demonstration. It does not provide investment, legal or tax advice and is not "
            + "affiliated with or endorsed by The Vanguard Group. Fund data is a snapshot of public information and may "
            + "be out of date.",
            Disclaimer.Text);
    }
}
