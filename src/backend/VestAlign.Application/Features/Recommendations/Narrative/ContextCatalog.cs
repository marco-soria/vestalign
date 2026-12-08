using System.Text.Json;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Suitability;

namespace VestAlign.Application.Features.Recommendations.Narrative;

/// <summary>
/// The file the offline tool writes and the Api embeds (ADR-0010). <c>assetClass</c> is an <see cref="AssetClass"/>
/// name or <c>None</c>; <c>reviewedOn</c> is null in a draft.
/// </summary>
public sealed record ContextCatalogFile(
    int Version,
    int PromptVersion,
    string Model,
    string ModelDigest,
    DateOnly GeneratedOn,
    DateOnly? ReviewedOn,
    IReadOnlyList<ContextCatalogEntry> Entries)
{
    public const string NoAssetClass = "None";

    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web);
}

public sealed record ContextCatalogEntry(string Profile, string AssetClass, string Text);

/// <summary>The context paragraph of a narrative and its provenance; the SPA labels it as written by a model.</summary>
public sealed record NarrativeContext(string Text, string Model, int CatalogVersion, DateOnly ReviewedOn);

/// <summary>
/// The loaded catalog: only the valid entries of a reviewed catalog written with the current
/// <see cref="ContextPrompt.Version"/>. Loading never throws: a missing or unreadable file gives an empty catalog, a
/// draft or an old prompt version drops every entry, and an invalid or repeated entry is dropped and counted.
/// </summary>
public sealed class ContextCatalog
{
    private readonly IReadOnlyDictionary<ContextKey, string> _entries;

    private ContextCatalog(ContextCatalogFile? file, IReadOnlyDictionary<ContextKey, string> entries, int dropped)
    {
        File = file;
        _entries = entries;
        Dropped = dropped;
    }

    public static ContextCatalog Empty { get; } = new(null, new Dictionary<ContextKey, string>(), 0);

    /// <summary>The file as read, null when there was none or it was unreadable.</summary>
    public ContextCatalogFile? File { get; }

    public int Count => _entries.Count;

    public int Dropped { get; }

    public IEnumerable<ContextKey> Keys => _entries.Keys;

    public NarrativeContext? For(ContextKey key) =>
        File?.ReviewedOn is { } reviewedOn && _entries.TryGetValue(key, out var text)
            ? new NarrativeContext(text, File.Model, File.Version, reviewedOn)
            : null;

    public static ContextCatalog Read(Stream? stream, ContextParagraphValidator validator)
    {
        ArgumentNullException.ThrowIfNull(validator);
        if (stream is null)
        {
            return Empty;
        }

        ContextCatalogFile? file;
        try
        {
            file = JsonSerializer.Deserialize<ContextCatalogFile>(stream, ContextCatalogFile.Options);
        }
        catch (JsonException)
        {
            return Empty;
        }

        if (file?.Entries is null || file.Model is null)
        {
            return Empty;
        }

        // Main only holds a reviewed catalog of the current prompt; anything else serves nothing (no drafts).
        if (file.ReviewedOn is null || file.PromptVersion != ContextPrompt.Version)
        {
            return new ContextCatalog(file, new Dictionary<ContextKey, string>(), file.Entries.Count);
        }

        var entries = new Dictionary<ContextKey, string>();
        var dropped = 0;
        foreach (var entry in file.Entries)
        {
            if (Parse(entry) is { } key && validator.Validate(entry.Text).Count == 0 && entries.TryAdd(key, entry.Text))
            {
                continue;
            }

            dropped++;
        }

        // A key read twice is dropped both times: which of the two the author meant is unknown.
        var repeated = file.Entries.Select(Parse).OfType<ContextKey>().GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        foreach (var key in repeated.Where(entries.Remove))
        {
            dropped++;
        }

        return new ContextCatalog(file, entries, dropped);
    }

    private static ContextKey? Parse(ContextCatalogEntry? entry)
    {
        if (entry is null || !Enum.TryParse<ProfileLevel>(entry.Profile, out var profile) || !Enum.IsDefined(profile))
        {
            return null;
        }

        if (entry.AssetClass == ContextCatalogFile.NoAssetClass)
        {
            return new ContextKey(profile, null);
        }

        return Enum.TryParse<AssetClass>(entry.AssetClass, out var assetClass) && Enum.IsDefined(assetClass)
            ? new ContextKey(profile, assetClass)
            : null;
    }
}
