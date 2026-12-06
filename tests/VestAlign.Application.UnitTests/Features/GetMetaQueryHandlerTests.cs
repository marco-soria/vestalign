using VestAlign.Application.Features.Meta.GetMeta;
using VestAlign.Domain.Common;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.UnitTests.Features;

public sealed class GetMetaQueryHandlerTests
{
    [Fact]
    public async Task Handle_Always_ReturnsV1TheBaselineDisclaimerAndTheCurrentPolicyVersion()
    {
        var result = await new GetMetaQueryHandler().Handle(new GetMetaQuery(), TestContext.Current.CancellationToken);

        Assert.Equal("v1", result.Value.ApiVersion);
        Assert.Equal(Disclaimer.Text, result.Value.Disclaimer);
        Assert.False(string.IsNullOrWhiteSpace(result.Value.BuildVersion));
        Assert.Equal(SuitabilityPolicies.Current.Version, result.Value.SuitabilityPolicyVersion);
    }
}
