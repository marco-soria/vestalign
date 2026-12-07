namespace VestAlign.Domain.Prospectuses;

public enum ProspectusSourceKind
{
    Fetched,
    Uploaded,
}

/// <summary>Where a prospectus came from: fetched from the instrument's URL, or uploaded by an admin (no URL).</summary>
public sealed record ProspectusSource
{
    private ProspectusSource(ProspectusSourceKind kind, string? url)
    {
        Kind = kind;
        Url = url;
    }

    public ProspectusSourceKind Kind { get; private init; }

    public string? Url { get; private init; }

    public static ProspectusSource Uploaded { get; } = new(ProspectusSourceKind.Uploaded, null);

    public static ProspectusSource Fetched(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        return new ProspectusSource(ProspectusSourceKind.Fetched, url);
    }
}
