using System.Globalization;
using System.Text.RegularExpressions;
using VestAlign.Application.Features.Catalog.ImportCatalog;

namespace VestAlign.Infrastructure.Catalog;

/// <summary>
/// The newest <c>samples/instruments/vanguard-sample-&lt;date&gt;.json</c> shipped with the Api, embedded at build time
/// (see the project file). Newest by the date in the file name, which must equal the file's <c>snapshotDate</c>.
/// </summary>
internal sealed partial class EmbeddedCatalogManifestSource : ICatalogManifestSource
{
    public CatalogManifest Load()
    {
        var assembly = typeof(EmbeddedCatalogManifestSource).Assembly;
        var newest = assembly.GetManifestResourceNames()
            .Select(name => (Name: name, Match: FileName().Match(name)))
            .Where(resource => resource.Match.Success)
            .Select(resource => (resource.Name, Date: DateOnly.ParseExact(resource.Match.Groups["date"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture)))
            .OrderByDescending(resource => resource.Date)
            .FirstOrDefault();
        if (newest.Name is null)
        {
            throw new InvalidOperationException("No catalog manifest is embedded in the Infrastructure assembly.");
        }

        using var stream = assembly.GetManifestResourceStream(newest.Name)!;
        var manifest = CatalogManifestReader.Read(stream);
        return manifest.SnapshotDate == newest.Date
            ? manifest
            : throw new InvalidOperationException($"The snapshot date of {newest.Name} does not match its file name.");
    }

    [GeneratedRegex(@"^VestAlign\.Catalog\.vanguard-sample-(?<date>\d{4}-\d{2}-\d{2})\.json$", RegexOptions.CultureInvariant)]
    private static partial Regex FileName();
}
