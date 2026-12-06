using System.Globalization;

namespace VestAlign.Domain.Prospectuses;

/// <summary>The source line every prospectus response carries.</summary>
public static class ProspectusAttribution
{
    public static string For(DateTimeOffset ingestedAt) =>
        string.Create(CultureInfo.InvariantCulture,
            $"Source: the fund's summary prospectus, ingested {ingestedAt:yyyy-MM-dd}. VestAlign is not affiliated with or endorsed by The Vanguard Group.");
}
