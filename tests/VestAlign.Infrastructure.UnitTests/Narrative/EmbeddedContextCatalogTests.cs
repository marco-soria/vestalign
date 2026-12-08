using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Infrastructure.Narrative;

namespace VestAlign.Infrastructure.UnitTests.Narrative;

/// <summary>
/// The review gate of ADR-0010: main only holds a reviewed catalog of the current prompt with every key valid. A
/// prompt change or a new enum value fails here until a new catalog is generated and reviewed.
/// </summary>
public sealed class EmbeddedContextCatalogTests
{
    private static readonly ContextCatalog Catalog = EmbeddedContextCatalog.Load();

    [Fact]
    public void Catalog_IsReviewedAndWrittenWithTheCurrentPrompt()
    {
        Assert.NotNull(Catalog.File);
        Assert.NotNull(Catalog.File.ReviewedOn);
        Assert.Equal(ContextPrompt.Version, Catalog.File.PromptVersion);
        Assert.False(string.IsNullOrWhiteSpace(Catalog.File.Model));
        Assert.Matches("^[0-9a-f]{64}$", Catalog.File.ModelDigest);
    }

    [Fact]
    public void Catalog_HasEveryKeyValidAndNothingDropped()
    {
        Assert.Equal(0, Catalog.Dropped);
        Assert.Equal(ContextKeys.All.ToHashSet(), Catalog.Keys.ToHashSet());
        Assert.All(ContextKeys.All, key => Assert.NotNull(Catalog.For(key)));
    }
}
