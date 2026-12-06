using VestAlign.Domain.Common;

namespace VestAlign.Domain.Catalog;

/// <summary>An absolute https URL.</summary>
public sealed record HttpsUrl
{
    public static readonly Error Invalid =
        new("Catalog.UrlInvalid", "A URL must be absolute and use https.", ErrorType.Validation);

    private HttpsUrl(Uri value) => Value = value;

    public Uri Value { get; }

    /// <summary>The host in lower case.</summary>
    public string Host => Value.IdnHost;

    public static Result<HttpsUrl> Create(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0
            ? new HttpsUrl(uri)
            : Invalid;

    public override string ToString() => Value.AbsoluteUri;
}
