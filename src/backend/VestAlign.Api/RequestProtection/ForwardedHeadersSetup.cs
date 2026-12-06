using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace VestAlign.Api.RequestProtection;

/// <summary>
/// Client IP and scheme from <c>X-Forwarded-For</c> / <c>X-Forwarded-Proto</c>, trusted only from known peers (contract
/// row 7, API side; FinGuard D-459): <c>ForwardedHeaders:KnownNetworks</c> (comma-separated CIDR list) or, when empty,
/// loopback only. No "trust all" switch: VestAlign has no host with unfixed proxy addresses.
/// </summary>
internal static class ForwardedHeadersSetup
{
    public const string KnownNetworksKey = "ForwardedHeaders:KnownNetworks";

    // ASP.NET Core's own switch: environment variable ASPNETCORE_FORWARDEDHEADERS_ENABLED.
    private const string PlatformEnabledKey = "ForwardedHeaders_Enabled";

    public static IHostApplicationBuilder AddVestAlignForwardedHeaders(this IHostApplicationBuilder builder)
    {
        // Parsed here so a bad value fails the start, not the first request.
        var knownNetworks = ParseNetworks(builder.Configuration[KnownNetworksKey]);

        // Registered after the platform's own setup, so it also governs the platform middleware when that switch is on.
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // Only the entry the trusted proxy appended: anything further left was written by the client.
            options.ForwardLimit = 1;
            // Set the lists in full every time: ASPNETCORE_FORWARDEDHEADERS_ENABLED clears them before this runs.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            if (knownNetworks.Length > 0)
            {
                foreach (var network in knownNetworks)
                {
                    options.KnownIPNetworks.Add(network);
                }

                return;
            }

            // ASP.NET Core's defaults: a proxy on the same machine only.
            options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Loopback, 8));
            options.KnownProxies.Add(IPAddress.IPv6Loopback);
        });
        return builder;
    }

    /// <summary>First in the pipeline, so every later middleware (rate limiting included) sees the client IP.</summary>
    public static WebApplication UseVestAlignForwardedHeaders(this WebApplication app)
    {
        // With ASPNETCORE_FORWARDEDHEADERS_ENABLED the platform already runs the same middleware first, with the options
        // above (known networks or loopback). Running it twice would consume a second, client-written entry.
        if (!app.Configuration.GetValue<bool>(PlatformEnabledKey))
        {
            app.UseForwardedHeaders();
        }

        return app;
    }

    /// <summary>Comma-separated CIDR ranges such as <c>10.90.0.0/24</c>; the message names the key, not the value.</summary>
    internal static System.Net.IPNetwork[] ParseNetworks(string? value)
    {
        var entries = (value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var networks = new System.Net.IPNetwork[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            // TryParse accepts a bare address as a /32 network; require the prefix so a typo is not silently narrowed.
            if (!entries[i].Contains('/', StringComparison.Ordinal) || !System.Net.IPNetwork.TryParse(entries[i], out networks[i]))
            {
                throw new InvalidOperationException(
                    $"'{KnownNetworksKey}' must be a comma-separated list of CIDR ranges such as 10.90.0.0/24.");
            }
        }

        return networks;
    }
}
