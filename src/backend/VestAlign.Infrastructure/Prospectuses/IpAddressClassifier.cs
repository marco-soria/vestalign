using System.Net;
using System.Net.Sockets;

namespace VestAlign.Infrastructure.Prospectuses;

/// <summary>
/// Whether an address is public (globally routable unicast). Rejects private, loopback, link-local, unique-local,
/// shared (CGNAT), documentation, benchmark, multicast and reserved ranges. IPv4-mapped and 6to4 IPv6 addresses are
/// judged by their IPv4 address; any other IPv6 address must be global unicast (2000::/3) and not Teredo or documentation.
/// </summary>
internal static class IpAddressClassifier
{
    private static readonly (IPAddress Network, int PrefixLength)[] NonPublicIPv4 =
    [
        (IPAddress.Parse("0.0.0.0"), 8),
        (IPAddress.Parse("10.0.0.0"), 8),
        (IPAddress.Parse("100.64.0.0"), 10),
        (IPAddress.Parse("127.0.0.0"), 8),
        (IPAddress.Parse("169.254.0.0"), 16),
        (IPAddress.Parse("172.16.0.0"), 12),
        (IPAddress.Parse("192.0.0.0"), 24),
        (IPAddress.Parse("192.0.2.0"), 24),
        (IPAddress.Parse("192.88.99.0"), 24),
        (IPAddress.Parse("192.168.0.0"), 16),
        (IPAddress.Parse("198.18.0.0"), 15),
        (IPAddress.Parse("198.51.100.0"), 24),
        (IPAddress.Parse("203.0.113.0"), 24),
        (IPAddress.Parse("224.0.0.0"), 4),
        (IPAddress.Parse("240.0.0.0"), 4),
    ];

    private static readonly (IPAddress Network, int PrefixLength)[] NonPublicGlobalIPv6 =
    [
        (IPAddress.Parse("2001::"), 32),
        (IPAddress.Parse("2001:db8::"), 32),
    ];

    private static readonly IPNetwork GlobalUnicast = IPNetwork.Parse("2000::/3");
    private static readonly IPNetwork SixToFour = IPNetwork.Parse("2002::/16");

    public static bool IsPublic(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.IsIPv4MappedToIPv6)
        {
            return IsPublic(address.MapToIPv4());
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return !NonPublicIPv4.Any(range => new IPNetwork(range.Network, range.PrefixLength).Contains(address));
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6 || !GlobalUnicast.Contains(address))
        {
            return false;
        }

        if (SixToFour.Contains(address))
        {
            var bytes = address.GetAddressBytes();
            return IsPublic(new IPAddress(bytes.AsSpan(2, 4)));
        }

        return !NonPublicGlobalIPv6.Any(range => new IPNetwork(range.Network, range.PrefixLength).Contains(address));
    }
}
