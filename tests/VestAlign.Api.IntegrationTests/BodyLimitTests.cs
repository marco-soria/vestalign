using System.Net;

namespace VestAlign.Api.IntegrationTests;

// Contract row 13 / VA-AR-002: Kestrel accepts request bodies up to 10 MB (prospectus PDFs); larger ones are 413. Real
// Kestrel, because TestServer does not enforce MaxRequestBodySize.
public sealed class BodyLimitTests(PostgresFixture postgres)
{
    private const int TenMegabytes = 10 * 1024 * 1024;
    private static readonly Uri Probe = new(ErrorProbe.BodyPath, UriKind.Relative);

    [Theory]
    [InlineData(TenMegabytes, HttpStatusCode.NoContent)]
    [InlineData(TenMegabytes + 1, HttpStatusCode.RequestEntityTooLarge)]
    public async Task Body_SizeAgainst10MbLimit_ReturnsStatus(int size, HttpStatusCode expected)
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: ErrorProbe.Map);
        factory.UseKestrel(0);
        using var client = factory.CreateClient();
        using var content = new ByteArrayContent(new byte[size]);

        using var response = await client.PostAsync(Probe, content, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }
}
