using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using VestAlign.Application.Features.Catalog.ImportCatalog;

namespace VestAlign.Infrastructure.Catalog;

/// <summary>
/// Reads a manifest strictly: exact camelCase names, no unknown properties, no numbers as strings, nulls only where the
/// field is nullable, every field present. Only the documentation keys <c>$comment</c> and <c>fieldNotes</c> are
/// skipped. A file that fails here is a bug in the shipped manifest, so it throws.
/// </summary>
public static class CatalogManifestReader
{
    private static readonly string[] DocumentationKeys = ["$comment", "fieldNotes"];

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    public static CatalogManifest Read(Stream json)
    {
        var root = JsonNode.Parse(json) as JsonObject ?? throw new JsonException("The catalog manifest must be a JSON object.");
        foreach (var key in DocumentationKeys)
        {
            root.Remove(key);
        }

        return root.Deserialize<CatalogManifest>(Options) ?? throw new JsonException("The catalog manifest is empty.");
    }
}
