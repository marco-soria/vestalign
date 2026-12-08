using VestAlign.Domain.Catalog;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The key of a context paragraph (ADR-0010): the profile and the asset class of the primary pick, null when there is
/// none. Both are enums, so the prompt built from a key carries no user data.
/// </summary>
public sealed record ContextKey(ProfileLevel Profile, AssetClass? AssetClass);

public static class ContextKeys
{
    /// <summary>Every key, derived from the enums: 4 profiles × (4 asset classes + none) = 20.</summary>
    public static IReadOnlyList<ContextKey> All { get; } =
    [
        .. from profile in Enum.GetValues<ProfileLevel>()
           from assetClass in Enum.GetValues<AssetClass>().Select(a => (AssetClass?)a).Append(null)
           select new ContextKey(profile, assetClass),
    ];

    public static ContextKey For(Recommendation recommendation)
    {
        ArgumentNullException.ThrowIfNull(recommendation);
        return new ContextKey(recommendation.Profile.Level, recommendation.Details.Primary?.Instrument.AssetClass);
    }
}
