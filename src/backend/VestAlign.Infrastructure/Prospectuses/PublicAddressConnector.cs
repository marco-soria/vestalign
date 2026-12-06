using System.Net;
using System.Net.Sockets;

namespace VestAlign.Infrastructure.Prospectuses;

/// <summary>
/// <see cref="SocketsHttpHandler.ConnectCallback"/> that resolves the host itself and connects only when every resolved
/// address is public. Checking at connect time, on the addresses actually used, defeats DNS rebinding.
/// </summary>
internal static class PublicAddressConnector
{
    public static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken);
        if (addresses.Length == 0 || !addresses.All(IpAddressClassifier.IsPublic))
        {
            throw new NonPublicAddressException();
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}

/// <summary>The prospectus host resolved to a non-public address; the connection was not opened.</summary>
internal sealed class NonPublicAddressException() : IOException("The host resolved to a non-public address.");
