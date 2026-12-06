using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VestAlign.Application.Features.Catalog.ImportCatalog;
using VestAlign.Infrastructure.Catalog;

namespace VestAlign.Api.IntegrationTests;

/// <summary>The manifest shipped with the Api, and synthetic variants of it that tests import instead.</summary>
internal static class CatalogManifests
{
    public const string ShippedResource = "VestAlign.Catalog.vanguard-sample-2026-12-05.json";
    public static readonly DateOnly ShippedDate = new(2026, 12, 5);

    public static CatalogManifest Shipped()
    {
        using var stream = typeof(CatalogManifestReader).Assembly.GetManifestResourceStream(ShippedResource)!;
        return CatalogManifestReader.Read(stream);
    }

    /// <summary>Replaces the startup import's manifest with <paramref name="manifest"/>.</summary>
    public static Action<IWebHostBuilder> Importing(CatalogManifest manifest) =>
        builder => builder.ConfigureServices(services => services.AddSingleton<ICatalogManifestSource>(new Fixed(manifest)));

    private sealed class Fixed(CatalogManifest manifest) : ICatalogManifestSource
    {
        public CatalogManifest Load() => manifest;
    }
}
