using VestAlign.Domain.Catalog;
using VestAlign.Domain.Recommendations;

namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The key of a context paragraph (ADR-0010): the asset class of the primary pick, null when there is none. The profile
/// is never part of it: a model must not tie a profile to holdings (ADR-0002); the profile stays in the template.
/// </summary>
public sealed record ContextKey(AssetClass? AssetClass)
{
    /// <summary>The key's name in the catalog file: the <see cref="Domain.Catalog.AssetClass"/> name or <c>None</c>.</summary>
    public override string ToString() => AssetClass?.ToString() ?? ContextCatalogFile.NoAssetClass;
}

public static class ContextKeys
{
    /// <summary>Every key, derived from the enum: 4 asset classes + none = 5.</summary>
    public static IReadOnlyList<ContextKey> All { get; } =
        [.. Enum.GetValues<AssetClass>().Select(a => new ContextKey(a)), new ContextKey(null)];

    public static ContextKey For(Recommendation recommendation)
    {
        ArgumentNullException.ThrowIfNull(recommendation);
        return new ContextKey(recommendation.Details.Primary?.Instrument.AssetClass);
    }
}
