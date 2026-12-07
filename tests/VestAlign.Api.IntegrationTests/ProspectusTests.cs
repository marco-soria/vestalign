using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Npgsql;
using VestAlign.Api.Authentication;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;
using VestAlign.Tests.Shared;

namespace VestAlign.Api.IntegrationTests;

// Prospectuses are catalog data, not user-owned: the authorization matrix stands in for the ownership-isolation case.
// The fetcher is replaced by a fake: no test calls Vanguard. Each test gets its own database (rows are counted).
public sealed class ProspectusTests(PostgresFixture postgres)
{
    private const string Ticker = "VTI";
    private const string UploadPath = $"/api/v1/admin/instruments/{Ticker}/prospectus";
    private const string FetchPath = $"{UploadPath}/fetch";
    private const string ReadPath = $"/api/v1/instruments/{Ticker}/prospectus";
    private const string SectionPath = $"{UploadPath}/sections/PrincipalRisks";
    private const string InvestorObjectId = "00000000-0000-4000-8000-0000000000b7";
    private static readonly byte[] EtfPdf = SyntheticProspectusPdf.Build(SyntheticProspectusPdf.EtfLines);
    private static readonly byte[] MutualFundPdf = SyntheticProspectusPdf.Build(SyntheticProspectusPdf.MutualFundLines);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Upload_SameFileTwiceThenChangedFile_CreatedUnchangedThenNewCurrentKeepingOld()
    {
        var (factory, connection) = await StartAsync();
        await using var _ = factory;
        using var admin = Client(factory, admin: true);

        using var first = await UploadAsync(admin, EtfPdf);
        using var second = await UploadAsync(admin, EtfPdf);
        var rowsAfterSecond = await CountAsync(connection, "prospectus_documents");
        using var third = await UploadAsync(admin, MutualFundPdf);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.OK, HttpStatusCode.Created), (first.StatusCode, second.StatusCode, third.StatusCode));
        Assert.Equal(ReadPath, first.Headers.Location!.OriginalString);
        var firstBody = await JsonAsync(first);
        Assert.Equal("Created", firstBody.GetProperty("status").GetString());
        Assert.Equal(11, firstBody.GetProperty("sectionsFound").GetArrayLength());
        Assert.Equal(3, firstBody.GetProperty("pageCount").GetInt32());
        Assert.Equal("Unchanged", (await JsonAsync(second)).GetProperty("status").GetString());
        Assert.Equal(1, rowsAfterSecond);
        Assert.Equal((2L, 1L), (await CountAsync(connection, "prospectus_documents"), await CountAsync(connection, "prospectus_documents WHERE is_current")));
        Assert.Equal(22, await CountAsync(connection, "prospectus_sections"));
    }

    [Fact]
    public async Task Upload_OlderFileAgain_ReinstatesWithoutNewRows()
    {
        var (factory, connection) = await StartAsync();
        await using var _ = factory;
        using var admin = Client(factory, admin: true);
        (await UploadAsync(admin, EtfPdf)).Dispose();
        (await UploadAsync(admin, MutualFundPdf)).Dispose();

        using var response = await UploadAsync(admin, EtfPdf);

        Assert.Equal("Reinstated", (await JsonAsync(response)).GetProperty("status").GetString());
        Assert.Equal((2L, 1L), (await CountAsync(connection, "prospectus_documents"), await CountAsync(connection, "prospectus_documents WHERE is_current")));
    }

    [Fact]
    public async Task Upload_WithoutPrincipalRisks_CreatedWithCitationWarning()
    {
        var (factory, _) = await StartAsync();
        await using var __ = factory;
        using var admin = Client(factory, admin: true);

        using var response = await UploadAsync(admin, SyntheticProspectusPdf.Build(SyntheticProspectusPdf.WithoutPrincipalRisks(SyntheticProspectusPdf.EtfLines)));

        var body = await JsonAsync(response);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(["PrincipalRisks"], body.GetProperty("missingKinds").EnumerateArray().Select(e => e.GetString()));
        var warning = Assert.Single(body.GetProperty("warnings").EnumerateArray());
        Assert.Equal((ProspectusErrors.CitationSectionMissing, "PrincipalRisks"),
            (warning.GetProperty("code").GetString(), warning.GetProperty("kind").GetString()));
    }

    [Theory]
    [InlineData(false, HttpStatusCode.UnprocessableEntity, "Prospectus.NotPdf")]
    [InlineData(true, HttpStatusCode.RequestEntityTooLarge, "Prospectus.FileTooLarge")]
    public async Task Upload_BadFile_RejectsWithCode(bool oversized, HttpStatusCode status, string code)
    {
        var (factory, connection) = await StartAsync();
        await using var _ = factory;
        using var admin = Client(factory, admin: true);
        var bytes = oversized ? new byte[ProspectusErrors.MaxFileBytes + 1] : "<html>not a pdf</html>"u8.ToArray();

        using var response = await UploadAsync(admin, bytes);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await JsonAsync(response)).GetProperty("code").GetString());
        Assert.Equal(0, await CountAsync(connection, "prospectus_documents"));
    }

    [Fact]
    public async Task Upload_NoFileField_Returns400FileRequired()
    {
        var (factory, _) = await StartAsync();
        await using var __ = factory;
        using var admin = Client(factory, admin: true);
        using var form = new MultipartFormDataContent { { new StringContent("x"), "other" } };

        using var response = await admin.PostAsync(new Uri(UploadPath, UriKind.Relative), form, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProspectusErrors.FileRequired.Code, (await JsonAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Fetch_UrlInBodyOrQuery_IsIgnoredAndInstrumentUrlIsUsed()
    {
        var fetcher = new FakeFetcher(EtfPdf);
        var (factory, _) = await StartAsync(fetcher);
        await using var __ = factory;
        using var admin = Client(factory, admin: true);

        using var response = await admin.PostAsJsonAsync(
            new Uri($"{FetchPath}?url=https://evil.example.com/x.pdf", UriKind.Relative), new { url = "http://169.254.169.254/" }, _ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("https://personal1.vanguard.com/pub/Pdf/sp970.pdf", fetcher.RequestedUrl);
        using var investor = Client(factory, admin: false);
        using var read = await investor.GetAsync(new Uri(ReadPath, UriKind.Relative), _ct);
        var body = await JsonAsync(read);
        Assert.Equal(("Fetched", fetcher.RequestedUrl), (body.GetProperty("source").GetString(), body.GetProperty("sourceUrl").GetString()));
    }

    [Fact]
    public async Task Fetch_FetcherError_Returns422WithCodeAndStoresNothing()
    {
        var (factory, connection) = await StartAsync(new FakeFetcher(ProspectusErrors.RedirectRejected));
        await using var _ = factory;
        using var admin = Client(factory, admin: true);

        using var response = await admin.PostAsync(new Uri(FetchPath, UriKind.Relative), null, _ct);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Prospectus.RedirectRejected", (await JsonAsync(response)).GetProperty("code").GetString());
        Assert.Equal(0, await CountAsync(connection, "prospectus_documents"));
    }

    [Fact]
    public async Task Fetch_UnknownTicker_Returns404InstrumentNotFound()
    {
        var (factory, _) = await StartAsync();
        await using var __ = factory;
        using var admin = Client(factory, admin: true);

        using var response = await admin.PostAsync(new Uri("/api/v1/admin/instruments/ZZZZ/prospectus/fetch", UriKind.Relative), null, _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(Instrument.NotFound.Code, (await JsonAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Read_BeforeIngestion_Returns404NotIngested()
    {
        var (factory, _) = await StartAsync();
        await using var __ = factory;
        using var investor = Client(factory, admin: false);

        using var response = await investor.GetAsync(new Uri(ReadPath, UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProspectusErrors.NotIngested.Code, (await JsonAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task AuthorizationMatrix_InvestorAnonymousAdmin_GetExpectedStatuses()
    {
        var (factory, _) = await StartAsync();
        await using var __ = factory;
        using var admin = Client(factory, admin: true);
        using var investor = Client(factory, admin: false);
        using var anonymous = factory.CreateClient();
        (await UploadAsync(admin, EtfPdf)).Dispose();

        var statuses = new List<(string, HttpStatusCode)>();
        foreach (var (name, client) in new[] { ("investor", investor), ("anonymous", anonymous), ("admin", admin) })
        {
            using var upload = await UploadAsync(client, EtfPdf);
            using var fetch = await client.PostAsync(new Uri(FetchPath, UriKind.Relative), null, _ct);
            using var section = await client.GetAsync(new Uri(SectionPath, UriKind.Relative), _ct);
            using var read = await client.GetAsync(new Uri(ReadPath, UriKind.Relative), _ct);
            statuses.AddRange([($"{name} upload", upload.StatusCode), ($"{name} fetch", fetch.StatusCode),
                ($"{name} section", section.StatusCode), ($"{name} read", read.StatusCode)]);
        }

        Assert.Equal(
        [
            ("investor upload", HttpStatusCode.Forbidden), ("investor fetch", HttpStatusCode.Forbidden),
            ("investor section", HttpStatusCode.Forbidden), ("investor read", HttpStatusCode.OK),
            ("anonymous upload", HttpStatusCode.Unauthorized), ("anonymous fetch", HttpStatusCode.Unauthorized),
            ("anonymous section", HttpStatusCode.Unauthorized), ("anonymous read", HttpStatusCode.Unauthorized),
            ("admin upload", HttpStatusCode.OK), ("admin fetch", HttpStatusCode.OK),
            ("admin section", HttpStatusCode.OK), ("admin read", HttpStatusCode.OK),
        ], statuses);
    }

    [Fact]
    public async Task Read_Investor_GetsMetadataWithoutTextAndAdminGetsSectionText()
    {
        var (factory, _) = await StartAsync();
        await using var __ = factory;
        using var admin = Client(factory, admin: true);
        using var investor = Client(factory, admin: false);
        (await UploadAsync(admin, EtfPdf)).Dispose();

        using var read = await investor.GetAsync(new Uri(ReadPath, UriKind.Relative), _ct);
        using var section = await admin.GetAsync(new Uri(SectionPath, UriKind.Relative), _ct);

        var metadata = await read.Content.ReadAsStringAsync(_ct);
        Assert.DoesNotContain("Stock market risk", metadata, StringComparison.Ordinal);
        var body = JsonDocument.Parse(metadata).RootElement;
        Assert.Equal(("Uploaded", 64), (body.GetProperty("source").GetString(), body.GetProperty("hash").GetString()!.Length));
        Assert.Equal(Enumerable.Range(1, 11), body.GetProperty("sections").EnumerateArray().Select(e => e.GetProperty("ordinal").GetInt32()));
        Assert.StartsWith("Source: the fund's summary prospectus", body.GetProperty("attribution").GetString(), StringComparison.Ordinal);
        Assert.Contains("Stock market risk", (await JsonAsync(section)).GetProperty("text").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Database_SecondCurrentDocumentForInstrument_IsRejectedByExclusionConstraint()
    {
        var (factory, connection) = await StartAsync();
        await using var _ = factory;
        using var admin = Client(factory, admin: true);
        (await UploadAsync(admin, EtfPdf)).Dispose();

        // Test-owned SQL: a second current row for the same instrument.
        var exception = await Assert.ThrowsAsync<PostgresException>(() => TestDatabase.ScalarAsync(connection,
            "INSERT INTO vestalign.prospectus_documents (id, instrument_id, sha256, page_count, ingested_at, is_current, source_kind) " +
            $"SELECT gen_random_uuid(), instrument_id, '{new string('0', 64)}', 1, now(), true, 'Uploaded' FROM vestalign.prospectus_documents RETURNING 1",
            _ct));

        Assert.Equal((PostgresErrorCodes.ExclusionViolation, "ex_prospectus_documents_one_current"), (exception.SqlState, exception.ConstraintName));
    }

    [Fact]
    public async Task Ingestion_EveryLogLevel_ContainsNoSectionText()
    {
        var (factory, _) = await StartAsync(configure: builder =>
        {
            builder.UseSetting("Logging:LogLevel:Default", "Trace");
            builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Trace");
            builder.ConfigureTestServices(services => services.AddLogging(logging => logging.AddFakeLogging()));
        });
        await using var _ = factory;
        using var admin = Client(factory, admin: true);

        (await UploadAsync(admin, EtfPdf)).Dispose();
        (await admin.GetAsync(new Uri(SectionPath, UriKind.Relative), _ct)).Dispose();

        var logs = factory.Services.GetFakeLogCollector().GetSnapshot();
        var bodyLines = SyntheticProspectusPdf.EtfLines.Where(line => line.EndsWith('.')).ToList();
        Assert.Contains(logs, record => record.Message.StartsWith($"Prospectus {Ticker} Created", StringComparison.Ordinal));
        Assert.All(logs, record =>
        {
            var text = $"{record.Message} {record.Exception}";
            Assert.DoesNotContain(bodyLines, line => text.Contains(line, StringComparison.Ordinal));
        });
    }

    private async Task<(VestAlignApiFactory Factory, string Connection)> StartAsync(
        FakeFetcher? fetcher = null, Action<IWebHostBuilder>? configure = null)
    {
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        var factory = EntraTokens.CreateFactory(connection, builder =>
        {
            builder.ConfigureTestServices(services => services.AddSingleton<IProspectusFetcher>(fetcher ?? new FakeFetcher(EtfPdf)));
            configure?.Invoke(builder);
        });
        factory.CreateClient().Dispose(); // starts the host: migrations and the catalog import run before the first request
        return (factory, connection);
    }

    private static HttpClient Client(VestAlignApiFactory factory, bool admin) =>
        EntraTokens.CreateClient(factory, EntraTokens.CreateToken(
            admin ? DevIdentities.Admin.ObjectId : InvestorObjectId,
            role: admin ? AuthorizationPolicies.CatalogAdminRole : null));

    private Task<HttpResponseMessage> UploadAsync(HttpClient client, byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var form = new MultipartFormDataContent { { file, "file", "prospectus.pdf" } };
        return client.PostAsync(new Uri(UploadPath, UriKind.Relative), form, _ct);
    }

    private async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync(_ct)).RootElement;

    // Test-owned table names and filters only.
    private Task<long> CountAsync(string connection, string tableAndFilter) =>
        TestDatabase.ScalarAsync(connection, $"SELECT count(*) FROM vestalign.{tableAndFilter}", _ct);

    private sealed class FakeFetcher(Result<byte[]> result) : IProspectusFetcher
    {
        public FakeFetcher(byte[] bytes)
            : this(Result<byte[]>.Success(bytes))
        {
        }

        public string? RequestedUrl { get; private set; }

        public Task<Result<byte[]>> FetchAsync(Instrument instrument, CancellationToken cancellationToken)
        {
            RequestedUrl = instrument.Attributes.SummaryProspectusUrl;
            return Task.FromResult(result);
        }
    }
}
