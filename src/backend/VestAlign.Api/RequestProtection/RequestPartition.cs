using System.Security.Cryptography;
using System.Text;

namespace VestAlign.Api.RequestProtection;

/// <summary>
/// The counter a request is charged to (adapted from FinGuard's RequestPartition, without tenants): the signed-in user,
/// as a hash of the token's issuer and object id, otherwise the client IP (the forwarded one when the peer is trusted).
/// <see cref="Kind"/> is safe to log; <see cref="Key"/> never is.
/// </summary>
public sealed record RequestPartition(string Kind, string Key)
{
    public const string UserKind = "user";
    public const string IpKind = "ip";

    public bool IsUser => Kind == UserKind;

    public static RequestPartition For(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var user = context.User;
        if (user.Identity?.IsAuthenticated == true && (user.FindFirst("oid") ?? user.FindFirst("sub")) is { } subject)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{user.FindFirst("iss")?.Value}\n{subject.Value}"));
            return new RequestPartition(UserKind, $"{UserKind}:{Convert.ToHexString(hash)}");
        }

        // No address (in-process test server): every such caller shares one partition.
        return new RequestPartition(IpKind, $"{IpKind}:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}");
    }
}
