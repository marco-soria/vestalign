using System.Net;
using System.Net.Sockets;

namespace VestAlign.Api.IntegrationTests;

public sealed class HealthTests(PostgresFixture postgres)
{
    private static readonly Uri Health = new("/health", UriKind.Relative);
    private static readonly Uri Alive = new("/alive", UriKind.Relative);

    [Fact]
    public async Task Health_DatabaseUp_Returns200()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Health, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Alive_Returns200()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Alive, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_DatabaseDown_Returns503()
    {
        await using var factory = new VestAlignApiFactory(
            $"Host=127.0.0.1;Port={ClosedPort()};Database=vestalign;Username=vestalign;Password=unused;Timeout=2",
            configure: VestAlignApiFactory.WithoutStartupMigration);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Health, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Health_IsAnonymousAndNotCached()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();
        Assert.Null(client.DefaultRequestHeaders.Authorization);

        using var response = await client.GetAsync(Health, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore, $"Cache-Control was '{response.Headers.CacheControl}'");
    }

    /// <summary>A local port nothing listens on: bound by the OS, then released.</summary>
    private static int ClosedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
