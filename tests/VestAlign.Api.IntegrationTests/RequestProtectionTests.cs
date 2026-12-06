using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace VestAlign.Api.IntegrationTests;

// Contract rows 7 (API side) and 13. The global per-IP limit shows whether X-Forwarded-For was honoured.
public sealed class RequestProtectionTests(PostgresFixture postgres)
{
    private const string KnownNetwork = "10.90.0.0/24";
    private const string KnownPeer = "10.90.0.5";
    private const string OutsidePeer = "192.0.2.9";
    private static readonly Uri Probe = new(ErrorProbe.ErrorsPath + "NotFound", UriKind.Relative);

    private static readonly (HttpStatusCode, HttpStatusCode, HttpStatusCode) Honoured =
        (HttpStatusCode.NotFound, HttpStatusCode.TooManyRequests, HttpStatusCode.NotFound);

    private static readonly (HttpStatusCode, HttpStatusCode, HttpStatusCode) Ignored =
        (HttpStatusCode.NotFound, HttpStatusCode.TooManyRequests, HttpStatusCode.TooManyRequests);

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task RateLimit_ProductionDefaults_21stAnonymousCallIs429WithRetryAfter()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: builder =>
        {
            ErrorProbe.Map(builder);
            EntraTokens.UseEnvironment(builder, "Production");
        });
        using var client = factory.CreateClient();

        for (var i = 0; i < 20; i++)
        {
            using var allowed = await client.GetAsync(Probe, _ct);
            Assert.Equal(HttpStatusCode.NotFound, allowed.StatusCode);
        }

        using var rejected = await client.GetAsync(Probe, _ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.True(rejected.Headers.RetryAfter?.Delta >= TimeSpan.FromSeconds(1));
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"code\":\"RateLimit.Exceeded\"", await rejected.Content.ReadAsStringAsync(_ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RateLimit_HealthAndAlive_AreExempt()
    {
        await using var factory = Host("127.0.0.1");
        using var client = factory.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            using var alive = await client.GetAsync(new Uri("/alive", UriKind.Relative), _ct);
            using var health = await client.GetAsync(new Uri("/health", UriKind.Relative), _ct);
            Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (alive.StatusCode, health.StatusCode));
        }
    }

    [Fact]
    public async Task ForwardedFor_NoKnownNetworksNonLoopbackPeer_IgnoresHeader()
    {
        await using var factory = Host(KnownPeer);

        Assert.Equal(Ignored, await TwoForwardedCallersAsync(factory));
    }

    [Fact]
    public async Task ForwardedFor_NoKnownNetworksLoopbackPeer_UsesForwardedIp()
    {
        await using var factory = Host("127.0.0.1");

        Assert.Equal(Honoured, await TwoForwardedCallersAsync(factory));
    }

    [Theory]
    [InlineData(KnownPeer, true)]
    [InlineData(OutsidePeer, false)]
    public async Task ForwardedFor_KnownNetworks_HonouredOnlyFromThatRange(string peer, bool honoured)
    {
        await using var factory = Host(peer, ("ForwardedHeaders:KnownNetworks", KnownNetwork));

        Assert.Equal(honoured ? Honoured : Ignored, await TwoForwardedCallersAsync(factory));
    }

    [Fact]
    public async Task ForwardedFor_PlatformSwitchOnNoKnownNetworksNonLoopbackPeer_IgnoresHeader()
    {
        // ASPNETCORE_FORWARDEDHEADERS_ENABLED clears the trusted lists; the Api restores loopback only.
        await using var factory = Host(KnownPeer, ("ForwardedHeaders_Enabled", "true"));

        Assert.Equal(Ignored, await TwoForwardedCallersAsync(factory));
    }

    [Fact]
    public async Task ForwardedFor_PlatformSwitchOnKnownNetworks_SpoofedLeftEntryDoesNotChangePartition()
    {
        await using var factory = Host(KnownPeer, ("ForwardedHeaders_Enabled", "true"), ("ForwardedHeaders:KnownNetworks", KnownNetwork));
        using var first = factory.CreateClient();
        first.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.1, 203.0.113.10");
        using var spoofed = factory.CreateClient();
        spoofed.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.2, 203.0.113.10");

        using var firstResponse = await first.GetAsync(Probe, _ct);
        using var spoofedResponse = await spoofed.GetAsync(Probe, _ct);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.TooManyRequests), (firstResponse.StatusCode, spoofedResponse.StatusCode));
    }

    [Theory]
    [InlineData("10.90.0.0")]
    [InlineData("not-a-network")]
    public async Task Startup_InvalidKnownNetworks_FailsWithClearMessage(string value)
    {
        await using var factory = Host(KnownPeer, ("ForwardedHeaders:KnownNetworks", value));

        var error = Assert.Throws<InvalidOperationException>(() => factory.Server);

        Assert.Contains("'ForwardedHeaders:KnownNetworks' must be a comma-separated list of CIDR ranges", error.Message, StringComparison.Ordinal);
    }

    // One anonymous request per minute, every request arriving from the given peer address.
    private VestAlignApiFactory Host(string peer, params (string Key, string Value)[] settings) =>
        new(postgres.ConnectionString, configure: builder =>
        {
            ErrorProbe.Map(builder);
            builder.UseSetting("RateLimiting:AnonymousPerMinute", "1");
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }

            // TestServer has no peer address; set it before any forwarded-headers middleware, the platform's included.
            builder.ConfigureServices(services =>
                services.Insert(0, ServiceDescriptor.Singleton<IStartupFilter>(new PeerAddressFilter(IPAddress.Parse(peer)))));
        });

    // Caller A twice, then caller B once, each with its own X-Forwarded-For (documentation addresses, RFC 5737).
    private async Task<(HttpStatusCode, HttpStatusCode, HttpStatusCode)> TwoForwardedCallersAsync(VestAlignApiFactory factory)
    {
        using var callerA = factory.CreateClient();
        callerA.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.10");
        using var callerB = factory.CreateClient();
        callerB.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.20");

        using var first = await callerA.GetAsync(Probe, _ct);
        using var again = await callerA.GetAsync(Probe, _ct);
        using var other = await callerB.GetAsync(Probe, _ct);
        return (first.StatusCode, again.StatusCode, other.StatusCode);
    }

    private sealed class PeerAddressFilter(IPAddress peer) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = peer;
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
