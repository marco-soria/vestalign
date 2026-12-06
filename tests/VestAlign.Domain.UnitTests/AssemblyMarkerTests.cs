namespace VestAlign.Domain.UnitTests;

// Smoke test until the first Domain rules land: the project builds, references Domain and runs.
public sealed class AssemblyMarkerTests
{
    [Fact]
    public void AssemblyMarker_Always_BelongsToTheDomainAssembly()
    {
        Assert.Equal("VestAlign.Domain", typeof(AssemblyMarker).Assembly.GetName().Name);
    }
}
