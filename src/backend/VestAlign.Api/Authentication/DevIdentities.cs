namespace VestAlign.Api.Authentication;

/// <summary>A development user: a fixed object id, so the same user row is reused across restarts.</summary>
public sealed record DevIdentity(string Name, string ObjectId, bool IsCatalogAdmin);

/// <summary>The users of the development sign-in (ADR-0006). Never used outside Development.</summary>
public static class DevIdentities
{
    public const string Issuer = "https://dev-auth.vestalign.local/v2.0";
    public const string Audience = "vestalign-api-dev";

    public static readonly DevIdentity Investor = new("investor", "00000000-0000-4000-8000-00000000d001", false);
    public static readonly DevIdentity Admin = new("admin", "00000000-0000-4000-8000-00000000d002", true);

    public static DevIdentity? Find(string? name) =>
        new[] { Investor, Admin }.SingleOrDefault(identity => string.Equals(identity.Name, name, StringComparison.Ordinal));
}
