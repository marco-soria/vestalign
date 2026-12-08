using System.Text;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Catalog;

namespace VestAlign.Application.UnitTests.Features.Recommendations;

/// <summary>The loader of ADR-0010 never throws: bad input drops entries (counted) or gives an empty catalog.</summary>
public sealed class ContextCatalogTests
{
    private static readonly ContextKey Key = new(AssetClass.Equity);

    [Fact]
    public void Keys_AreFiveDerivedFromTheEnum_IncludingNoPrimaryPick()
    {
        Assert.Equal(5, ContextKeys.All.Count);
        Assert.Equal(5, ContextKeys.All.Distinct().Count());
        Assert.Contains(new ContextKey(null), ContextKeys.All);
        Assert.All(Enum.GetValues<AssetClass>(), a => Assert.Contains(new ContextKey(a), ContextKeys.All));
    }

    [Fact]
    public void Read_CompleteReviewedCatalog_ServesEveryKey()
    {
        var catalog = TestContextCatalog.Instance;

        Assert.Equal(5, catalog.Count);
        Assert.Equal(0, catalog.Dropped);
        Assert.Equal(TestContextCatalog.Expected(Key), catalog.For(Key));
    }

    [Fact]
    public void Read_NoStream_IsEmpty()
    {
        var catalog = ContextCatalog.Read(null, TestContextCatalog.Validator);

        Assert.Same(ContextCatalog.Empty, catalog);
        Assert.Null(catalog.For(Key));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{\"version\": \"three\"}")]
    [InlineData("{\"version\": 3}")]
    public void Read_UnreadableJson_IsEmpty(string json)
    {
        var catalog = TestContextCatalog.Read(Encoding.UTF8.GetBytes(json));

        Assert.Equal(0, catalog.Count);
        Assert.Null(catalog.For(Key));
    }

    [Fact]
    public void Read_InvalidEntries_AreDroppedAndCounted()
    {
        var catalog = TestContextCatalog.Read([
            TestContextCatalog.Entry(Key, TestContextCatalog.Text(Key)),
            TestContextCatalog.Entry(new ContextKey(null), "Too short. It fails."),
            new ContextCatalogEntry("Crypto", TestContextCatalog.Text(Key)),
            new ContextCatalogEntry("", TestContextCatalog.Text(Key)),
            new ContextCatalogEntry("1", TestContextCatalog.Text(Key)),
            new ContextCatalogEntry(null!, TestContextCatalog.Text(Key)),
            new ContextCatalogEntry("Cash", null!),
        ]);

        Assert.Equal(1, catalog.Count);
        Assert.Equal(6, catalog.Dropped);
        Assert.NotNull(catalog.For(Key));
    }

    [Fact]
    public void Read_RepeatedKey_DropsBothCopies()
    {
        var other = new ContextKey(AssetClass.Cash);
        var catalog = TestContextCatalog.Read([
            TestContextCatalog.Entry(Key, TestContextCatalog.Text(Key)),
            TestContextCatalog.Entry(Key, TestContextCatalog.Text(other)),
            TestContextCatalog.Entry(other, TestContextCatalog.Text(other)),
        ]);

        Assert.Null(catalog.For(Key));
        Assert.NotNull(catalog.For(other));
        Assert.Equal(2, catalog.Dropped);
    }

    [Fact]
    public void Read_Draft_ServesNothing()
    {
        var file = TestContextCatalog.File(ContextKeys.All.Select(k => TestContextCatalog.Entry(k, TestContextCatalog.Text(k)))) with { ReviewedOn = null };

        var catalog = TestContextCatalog.Read(file);

        Assert.Equal(0, catalog.Count);
        Assert.Equal(5, catalog.Dropped);
        Assert.Null(catalog.For(Key));
    }

    [Fact]
    public void Read_OldPromptVersion_ServesNothing()
    {
        var file = TestContextCatalog.File(
            ContextKeys.All.Select(k => TestContextCatalog.Entry(k, TestContextCatalog.Text(k))), promptVersion: ContextPrompt.Version - 1);

        var catalog = TestContextCatalog.Read(file);

        Assert.Equal(0, catalog.Count);
        Assert.Equal(5, catalog.Dropped);
    }
}
