using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Infrastructure.Catalog;

namespace VestAlign.Infrastructure.Narrative;

/// <summary>
/// The reviewed context catalog (ADR-0010) shipped with the Api: <c>Narrative/context-catalog.json</c>, embedded at
/// build time (see the project file). Loading never throws; the fund names and tickers the validator forbids come from
/// the newest embedded instrument manifest.
/// </summary>
public static class EmbeddedContextCatalog
{
    public const string ResourceName = "VestAlign.Context.context-catalog.json";

    public static ContextCatalog Load() => Load(new EmbeddedCatalogManifestSource());

    /// <summary>The validator over the newest embedded manifest; the offline tool uses the same one.</summary>
    public static ContextParagraphValidator CreateValidator() => CreateValidator(new EmbeddedCatalogManifestSource());

    internal static ContextCatalog Load(ICatalogManifestSource manifests)
    {
        using var stream = typeof(EmbeddedContextCatalog).Assembly.GetManifestResourceStream(ResourceName);
        return ContextCatalog.Read(stream, CreateValidator(manifests));
    }

    private static ContextParagraphValidator CreateValidator(ICatalogManifestSource manifests)
    {
        var instruments = manifests.Load().Instruments;
        return new ContextParagraphValidator(instruments.Select(i => i.Name), instruments.Select(i => i.Ticker));
    }
}
