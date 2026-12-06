using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;
using VestAlign.Infrastructure.Prospectuses;

namespace VestAlign.Infrastructure.UnitTests.Prospectuses;

// A fake handler stands in for the network: no test calls Vanguard.
public sealed class VanguardProspectusFetcherTests
{
    private const string AllowedUrl = "https://personal1.vanguard.com/pub/Pdf/sp970.pdf";
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly FakeTimeProvider _time = new();

    [Fact]
    public async Task Fetch_PdfFromAllowedHost_ReturnsBytesAndRequestsInstrumentUrl()
    {
        var handler = new FakeHandler(_ => Pdf("%PDF-1.7 body"u8.ToArray()));

        var result = await Fetcher(handler).FetchAsync(Vti, _ct);

        Assert.Equal("%PDF-1.7 body"u8.ToArray(), result.Value);
        Assert.Equal(new Uri(AllowedUrl), handler.Requested);
    }

    [Theory]
    [InlineData("https://evil.example.com/pub/Pdf/sp970.pdf")]
    [InlineData("https://personal1.vanguard.com.evil.example/sp970.pdf")]
    [InlineData("http://personal1.vanguard.com/pub/Pdf/sp970.pdf")]
    [InlineData("https://personal1.vanguard.com:8443/pub/Pdf/sp970.pdf")]
    [InlineData("https://user@personal1.vanguard.com/pub/Pdf/sp970.pdf")]
    [InlineData("https://127.0.0.1/pub/Pdf/sp970.pdf")]
    public async Task Fetch_UrlNotOnAllowedHost_ReturnsHostNotAllowedWithoutRequest(string url)
    {
        var handler = new FakeHandler(_ => Pdf("%PDF-"u8.ToArray()));

        var result = await Fetcher(handler).FetchUrlAsync(url, _ct);

        Assert.Equal(ProspectusErrors.HostNotAllowed, result.Error);
        Assert.Null(handler.Requested);
    }

    [Theory]
    [InlineData(HttpStatusCode.Found)]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.TemporaryRedirect)]
    public async Task Fetch_RedirectToAnotherHost_ReturnsRedirectRejected(HttpStatusCode status)
    {
        var handler = new FakeHandler(_ =>
        {
            var response = new HttpResponseMessage(status);
            response.Headers.Location = new Uri("http://169.254.169.254/latest/meta-data/");
            return response;
        });

        var result = await Fetcher(handler).FetchAsync(Vti, _ct);

        Assert.Equal(ProspectusErrors.RedirectRejected, result.Error);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Fetch_OversizedStream_ReturnsTooLargeWithoutReadingAll()
    {
        var body = new EndlessPdfStream();
        var handler = new FakeHandler(_ => Pdf(new StreamContent(body)));

        var result = await Fetcher(handler).FetchAsync(Vti, _ct);

        Assert.Equal(ProspectusErrors.TooLarge, result.Error);
        Assert.InRange(body.BytesRead, ProspectusErrors.MaxFileBytes, ProspectusErrors.MaxFileBytes + (1024 * 1024));
    }

    [Fact]
    public async Task Fetch_DeclaredLengthOverLimit_ReturnsTooLargeBeforeReading()
    {
        var body = new EndlessPdfStream();
        var content = new StreamContent(body);
        content.Headers.ContentLength = ProspectusErrors.MaxFileBytes + 1L;

        var result = await Fetcher(new FakeHandler(_ => Pdf(content))).FetchAsync(Vti, _ct);

        Assert.Equal((ProspectusErrors.TooLarge, 0L), (result.Error, body.BytesRead));
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("application/octet-stream")]
    public async Task Fetch_WrongContentType_ReturnsNotPdf(string mediaType)
    {
        var handler = new FakeHandler(_ =>
        {
            var content = new ByteArrayContent("%PDF-1.7"u8.ToArray());
            content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        });

        var result = await Fetcher(handler).FetchAsync(Vti, _ct);

        Assert.Equal(ProspectusErrors.NotPdf, result.Error);
    }

    [Fact]
    public async Task Fetch_MissingMagicBytes_ReturnsNotPdf()
    {
        var result = await Fetcher(new FakeHandler(_ => Pdf("<html>not a pdf</html>"u8.ToArray()))).FetchAsync(Vti, _ct);

        Assert.Equal(ProspectusErrors.NotPdf, result.Error);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Fetch_ErrorStatus_ReturnsSourceUnavailable(HttpStatusCode status)
    {
        var result = await Fetcher(new FakeHandler(_ => new HttpResponseMessage(status))).FetchAsync(Vti, _ct);

        Assert.Equal(ProspectusErrors.SourceUnavailable, result.Error);
    }

    [Fact]
    public async Task Fetch_NoAnswerWithin30Seconds_ReturnsSourceUnavailable()
    {
        var handler = new FakeHandler(null);
        var fetch = Fetcher(handler).FetchAsync(Vti, _ct);
        await handler.Started.Task.WaitAsync(_ct);

        _time.Advance(TimeSpan.FromSeconds(31));

        Assert.Equal(ProspectusErrors.SourceUnavailable, (await fetch).Error);
    }

    [Fact]
    public async Task Fetch_ConnectionToNonPublicAddress_ReturnsHostNotAllowed()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("connect", new NonPublicAddressException()));

        var result = await Fetcher(handler).FetchAsync(Vti, _ct);

        Assert.Equal(ProspectusErrors.HostNotAllowed, result.Error);
    }

    [Fact]
    public void PrimaryHandler_Always_FollowsNoRedirectsAndUsesNoProxy()
    {
        using var handler = VanguardProspectusFetcher.CreatePrimaryHandler();

        Assert.Equal((false, false, true), (handler.AllowAutoRedirect, handler.UseProxy, handler.ConnectCallback is not null));
    }

    [Fact]
    public async Task ConnectCallback_LoopbackHost_RefusesBeforeConnecting()
    {
        using var client = new HttpClient(VanguardProspectusFetcher.CreatePrimaryHandler());

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri("https://localhost/"), _ct));

        Assert.IsType<NonPublicAddressException>(exception.InnerException);
    }

    private VanguardProspectusFetcher Fetcher(FakeHandler handler) =>
        new(new HttpClient(handler), _time, NullLogger<VanguardProspectusFetcher>.Instance);

    private static Instrument Vti { get; } = CreateVti();

    private static Instrument CreateVti()
    {
        var attributes = InstrumentAttributes.Create(
            "0970", "Example Fund", Vehicle.Etf, AssetClass.Equity, "Stock", "Stock", "Large Blend", ManagementStyle.Index,
            0.03m, new DateOnly(2025, 4, 29), 4, 1, new DateOnly(2001, 5, 24), HorizonClass.BroadEquity, null, null,
            "https://investor.vanguard.com/x", "https://investor.vanguard.com/y", AllowedUrl).Value;
        return Instrument.Create(Ticker.Create("VTI").Value, attributes, new DateOnly(2026, 12, 5));
    }

    private static HttpResponseMessage Pdf(byte[] bytes) => Pdf(new ByteArrayContent(bytes));

    private static HttpResponseMessage Pdf(HttpContent content)
    {
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    }

    /// <summary>Answers with <c>respond</c>; with null it never answers until cancelled.</summary>
    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage>? respond) : HttpMessageHandler
    {
        public Uri? Requested { get; private set; }

        public int Calls { get; private set; }

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requested = request.RequestUri;
            Calls++;
            Started.TrySetResult();
            if (respond is null)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return respond!(request);
        }
    }

    /// <summary>A body that never ends: the signature, then zeros. Counts what was read.</summary>
    private sealed class EndlessPdfStream : Stream
    {
        public long BytesRead { get; private set; }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => BytesRead; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count)
        {
            Array.Clear(buffer, offset, count);
            if (BytesRead == 0)
            {
                "%PDF-"u8.CopyTo(buffer.AsSpan(offset));
            }

            BytesRead += count;
            return count;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
