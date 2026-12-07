using System.Text.Json;
using System.Text.Json.Serialization;
using VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;

namespace VestAlign.Infrastructure.Embeddings;

/// <summary>
/// Reads and writes a seed strictly: exact camelCase names, no unknown properties, no numbers as strings, no nulls,
/// every field present. A file that fails here is a bug in the shipped seed, so it throws. The embedding tool writes
/// with the same options, so its output always reads back.
/// </summary>
public static class EmbeddingSeedReader
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    public static EmbeddingSeed Read(Stream json) =>
        JsonSerializer.Deserialize<EmbeddingSeed>(json, Options) ?? throw new JsonException("The embeddings seed is empty.");
}
