using VestAlign.Application.Features.Catalog.ImportCatalog;

namespace VestAlign.Infrastructure.Catalog;

/// <summary>The manifest the startup import applies. Tests replace it with a synthetic one.</summary>
public interface ICatalogManifestSource
{
    CatalogManifest Load();
}
