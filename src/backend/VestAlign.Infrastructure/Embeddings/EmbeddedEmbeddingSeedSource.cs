using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;

namespace VestAlign.Infrastructure.Embeddings;

/// <summary>The seed the startup import applies, or null when none ships. Tests replace it with a synthetic one.</summary>
public interface IEmbeddingSeedSource
{
    EmbeddingSeedFile? Load();
}

/// <summary>
/// The newest <c>samples/embeddings/prospectus-embeddings-&lt;date&gt;.json</c> shipped with the Api, embedded at build
/// time (see the project file). Newest by the date in the file name, which must equal the date of the header's
/// <c>createdAt</c> (UTC).
/// </summary>
internal sealed partial class EmbeddedEmbeddingSeedSource : IEmbeddingSeedSource
{
    public EmbeddingSeedFile? Load()
    {
        var assembly = typeof(EmbeddedEmbeddingSeedSource).Assembly;
        var newest = assembly.GetManifestResourceNames()
            .Select(name => (Name: name, Match: FileName().Match(name)))
            .Where(resource => resource.Match.Success)
            .Select(resource => (resource.Name, Date: DateOnly.ParseExact(resource.Match.Groups["date"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture)))
            .OrderByDescending(resource => resource.Date)
            .FirstOrDefault();
        if (newest.Name is null)
        {
            return null;
        }

        using var stream = new MemoryStream();
        using (var resource = assembly.GetManifestResourceStream(newest.Name)!)
        {
            resource.CopyTo(stream);
        }

        var hash = Convert.ToHexStringLower(SHA256.HashData(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
        stream.Position = 0;
        var seed = EmbeddingSeedReader.Read(stream);
        var fileName = newest.Name["VestAlign.Embeddings.".Length..];
        return DateOnly.FromDateTime(seed.Header.CreatedAt.UtcDateTime) == newest.Date
            ? new EmbeddingSeedFile(fileName, hash, seed)
            : throw new InvalidOperationException($"The creation date of {fileName} does not match its file name.");
    }

    [GeneratedRegex(@"^VestAlign\.Embeddings\.prospectus-embeddings-(?<date>\d{4}-\d{2}-\d{2})\.json$", RegexOptions.CultureInvariant)]
    private static partial Regex FileName();
}
