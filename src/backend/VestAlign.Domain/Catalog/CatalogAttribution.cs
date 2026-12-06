using System.Globalization;

namespace VestAlign.Domain.Catalog;

/// <summary>The source line every catalog response carries next to the disclaimer (Brief #11).</summary>
public static class CatalogAttribution
{
    public static string For(DateOnly snapshotDate) =>
        string.Create(CultureInfo.InvariantCulture,
            $"Fund data: public Vanguard information as of {snapshotDate:yyyy-MM-dd}. VestAlign is not affiliated with or endorsed by The Vanguard Group.");
}
