using Microsoft.Extensions.Primitives;

namespace VestAlign.Api.Http;

/// <summary>
/// Strong ETags over an opaque version string (ADR-0004): <c>"123"</c>. <c>If-Match</c> is read back to the bare
/// version; any other form (weak, a list, <c>*</c>) stays as sent and so never matches: a 412, not a 428.
/// </summary>
internal static class EntityTags
{
    public static string Format(string version) => $"\"{version}\"";

    /// <summary>The version named by <c>If-Match</c>, or null when the header is missing or empty.</summary>
    public static string? ExpectedVersion(StringValues ifMatch)
    {
        var value = ifMatch.ToString().Trim();
        if (value.Length == 0)
        {
            return null;
        }

        return value.Length >= 2 && value[0] == '"' && value.IndexOf('"', 1) == value.Length - 1
            ? value[1..^1]
            : value;
    }

    public static IResult NoContentWith(HttpResponse response, string version)
    {
        response.Headers.ETag = Format(version);
        return TypedResults.NoContent();
    }
}
