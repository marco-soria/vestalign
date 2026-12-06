namespace VestAlign.Application.UnitTests;

// Smoke test until the first Application rules land: the project builds, references Application and runs.
public sealed class AssemblyMarkerTests
{
    [Fact]
    public void AssemblyMarker_Always_BelongsToTheApplicationAssembly()
    {
        Assert.Equal("VestAlign.Application", typeof(AssemblyMarker).Assembly.GetName().Name);
    }
}
