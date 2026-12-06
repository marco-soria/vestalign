using System.Net;
using System.Net.Http.Headers;

namespace VestAlign.Api.IntegrationTests;

// Contract row 13 / VA-AR-002: Kestrel accepts request bodies up to 10 MB (prospectus PDFs); larger ones are 413. Real
// Kestrel, because TestServer does not enforce MaxRequestBodySize.
// Expect: 100-continue with a known Content-Length: Kestrel rejects an oversized body from its headers before the client
// sends it. Without it Kestrel answers 413 and closes the connection mid-upload, and on Linux the client fails with a
// broken pipe before it reads the response.
public sealed class BodyLimitTests(PostgresFixture postgres)
{
    private const int TenMegabytes = 10 * 1024 * 1024;
    private static readonly Uri Probe = new(ErrorProbe.BodyPath, UriKind.Relative);

    [Fact]
    public async Task Body_AtThe10MbLimit_IsAccepted()
    {
        using var response = await PostAsync(TenMegabytes);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Body_Over10MbLimit_Returns413ProblemDetails()
    {
        using var response = await PostAsync(TenMegabytes + 1);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"status\":413", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
    }

    private async Task<HttpResponseMessage> PostAsync(int size)
    {
        var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: ErrorProbe.Map);
        try
        {
            factory.UseKestrel(0);
            using var client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, Probe)
            {
                Content = new ByteArrayContent(new byte[size]),
            };
            request.Content.Headers.ContentLength = size;
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            request.Headers.ExpectContinue = true;

            var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            // Buffer the body so it can be read after the host is gone.
            await response.Content.LoadIntoBufferAsync(TestContext.Current.CancellationToken);
            return response;
        }
        finally
        {
            await factory.DisposeAsync();
        }
    }
}
