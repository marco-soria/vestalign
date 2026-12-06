using VestAlign.Application.Features.Meta.GetMeta;
using VestAlign.Domain.Common;

namespace VestAlign.Application.UnitTests.Features;

public sealed class GetMetaQueryHandlerTests
{
    [Fact]
    public async Task Handle_Always_ReturnsV1TheBaselineDisclaimerAndNoPolicyYet()
    {
        var result = await new GetMetaQueryHandler().Handle(new GetMetaQuery(), TestContext.Current.CancellationToken);

        Assert.Equal("v1", result.Value.ApiVersion);
        Assert.Equal(Disclaimer.Text, result.Value.Disclaimer);
        Assert.False(string.IsNullOrWhiteSpace(result.Value.BuildVersion));
        Assert.Null(result.Value.SuitabilityPolicyVersion);
    }
}
