using System.Text.Json;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.UnitTests.Features.Recommendations;

/// <summary>
/// A fixed, reviewed catalog with all 20 keys, so the golden narratives never depend on the embedded catalog the owner
/// edits during review. Each text names its key in words that pass the validator.
/// </summary>
internal static class TestContextCatalog
{
    public const string Model = "test-model:1b";
    public static readonly DateOnly ReviewedOn = new(2026, 12, 8);

    // Before Instance: static initializers run in order.
    public static ContextParagraphValidator Validator { get; } =
        new(["Test Total Stock Market Index Fund", "Test Short-Term Bond Fund"], ["TSTX", "TBND"]);

    public static ContextCatalog Instance { get; } = Read(ContextKeys.All.Select(k => Entry(k, Text(k))));

    public static string Text(ContextKey key) =>
        "This fixed paragraph stands in for a reviewed context paragraph in the unit tests of the narrative. " +
        $"It belongs to the {Ordinal(key.Profile)} profile and the {AssetWords(key.AssetClass)} key, and it is long " +
        "enough to pass every rule of the validator without trouble.";

    public static NarrativeContext Expected(ContextKey key) => new(Text(key), Model, 3, ReviewedOn);

    public static ContextCatalogEntry Entry(ContextKey key, string text) =>
        new(key.Profile.ToString(), key.AssetClass?.ToString() ?? ContextCatalogFile.NoAssetClass, text);

    public static ContextCatalogFile File(IEnumerable<ContextCatalogEntry> entries, DateOnly? reviewedOn = null, int promptVersion = ContextPrompt.Version) =>
        new(3, promptVersion, Model, "0123abcd", new DateOnly(2026, 12, 8), reviewedOn ?? ReviewedOn, [.. entries]);

    public static ContextCatalog Read(IEnumerable<ContextCatalogEntry> entries) => Read(File(entries));

    public static ContextCatalog Read(ContextCatalogFile file) => Read(JsonSerializer.SerializeToUtf8Bytes(file, ContextCatalogFile.Options));

    public static ContextCatalog Read(byte[] json)
    {
        using var stream = new MemoryStream(json);
        return ContextCatalog.Read(stream, Validator);
    }

    private static string Ordinal(ProfileLevel profile) => profile switch
    {
        ProfileLevel.Conservative => "first",
        ProfileLevel.Moderate => "second",
        ProfileLevel.Balanced => "third",
        _ => "fourth",
    };

    private static string AssetWords(AssetClass? assetClass) => assetClass switch
    {
        AssetClass.Cash => "cash",
        AssetClass.FixedIncome => "fixed income",
        AssetClass.MultiAsset => "multi-asset",
        AssetClass.Equity => "equity",
        _ => "no pick",
    };
}
