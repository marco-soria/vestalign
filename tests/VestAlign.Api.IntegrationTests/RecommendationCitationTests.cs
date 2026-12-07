using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using VestAlign.Api.Authentication;
using VestAlign.Tests.Shared;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// Citations of the Balanced 6-10 year golden case (VBIAX; VOO, VTV, VUG, VT, VASGX) from synthetic prospectuses uploaded
// through the admin endpoint. Each test runs on its own database, so its uploads do not reach other tests.
public sealed class RecommendationCitationTests(PostgresFixture postgres)
{
    private const int MaxExcerptLength = 501;
    private const string RiskSentence = "Synthetic risk sentence number";
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
    private static readonly string[] Recommended = ["VBIAX", "VOO", "VTV", "VUG", "VT", "VASGX"];
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_ProspectusesIngested_TwoIncludedCitationsPerRecommendedInstrumentAndGetIdentical()
    {
        await using var factory = await FactoryAsync();
        foreach (var ticker in Recommended)
        {
            await UploadAsync(factory, ticker, Prospectus(ticker));
        }

        using var client = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(client);
        using var created = await PostAsync(client, assessmentId);
        var createdJson = await created.Content.ReadAsStringAsync(_ct);
        using var read = await client.GetAsync(Uri(assessmentId), _ct);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(createdJson, await read.Content.ReadAsStringAsync(_ct));
        var body = JsonDocument.Parse(createdJson).RootElement;
        Assert.Equal(1, body.GetProperty("citationPolicyVersion").GetInt32());
        Assert.EndsWith(
            "Excerpts from Vanguard summary prospectuses, quoted for educational purposes; read the full document at the linked source.",
            body.GetProperty("attribution").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain("Notice.CitationsUnavailable", body.GetProperty("notices").EnumerateArray().Select(n => n.GetString()));
        var instruments = RecommendedInstruments(body);
        Assert.Equal(Recommended, instruments.Keys);
        foreach (var (ticker, citations) in instruments)
        {
            Assert.Equal(["InvestmentObjective", "PrincipalRisks"], citations.Select(c => c.GetProperty("section").GetString()));
            Assert.All(citations, c =>
            {
                Assert.Equal("Citation.Included", c.GetProperty("status").GetString());
                Assert.InRange(c.GetProperty("excerpt").GetString()!.Length, 1, MaxExcerptLength);
                Assert.Equal("Uploaded", c.GetProperty("document").GetProperty("source").GetString());
                Assert.Equal(12, c.GetProperty("document").GetProperty("hashPrefix").GetString()!.Length);
                Assert.StartsWith("https://", c.GetProperty("summaryProspectusUrl").GetString(), StringComparison.Ordinal);
            });
            Assert.Equal($"The Fund seeks synthetic growth for {ticker}.", citations[0].GetProperty("excerpt").GetString());
            Assert.True(citations[1].GetProperty("truncated").GetBoolean());
            Assert.EndsWith("…", citations[1].GetProperty("excerpt").GetString(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Create_NoDocumentOrNoPrincipalRisks_NotIngestedWithLinkAndSectionMissingForThatSectionOnly()
    {
        await using var factory = await FactoryAsync();
        await UploadAsync(factory, "VBIAX", Prospectus("VBIAX", withRisks: false));
        using var client = await SignedInAsync(factory, _ct);

        using var created = await PostAsync(client, await SubmitIdAsync(client));

        var instruments = RecommendedInstruments(await created.Content.ReadFromJsonAsync<JsonElement>(_ct));
        Assert.Equal(["Citation.Included", "Citation.SectionMissing"], instruments["VBIAX"].Select(c => c.GetProperty("status").GetString()));
        Assert.Equal(JsonValueKind.Null, instruments["VBIAX"][1].GetProperty("excerpt").ValueKind);
        Assert.Equal(JsonValueKind.Object, instruments["VBIAX"][1].GetProperty("document").ValueKind);
        Assert.All(instruments["VOO"], c =>
        {
            Assert.Equal("Citation.ProspectusNotIngested", c.GetProperty("status").GetString());
            Assert.Equal((JsonValueKind.Null, JsonValueKind.Null), (c.GetProperty("excerpt").ValueKind, c.GetProperty("document").ValueKind));
            Assert.StartsWith("https://", c.GetProperty("summaryProspectusUrl").GetString(), StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task Get_NewProspectusIngestedAfterCreation_CitationsByteIdenticalAndNewRecommendationCitesTheNewDocument()
    {
        await using var factory = await FactoryAsync();
        await UploadAsync(factory, "VBIAX", Prospectus("VBIAX"));
        using var client = await SignedInAsync(factory, _ct);
        var before = await SubmitIdAsync(client);
        using var created = await PostAsync(client, before);
        using var firstRead = await client.GetAsync(Uri(before), _ct);
        var snapshot = await firstRead.Content.ReadAsStringAsync(_ct);

        var newDocumentId = await UploadAsync(factory, "VBIAX", Prospectus("VBIAX", objective: "The Fund seeks a revised synthetic objective."));
        using var secondRead = await client.GetAsync(Uri(before), _ct);
        using var fresh = await PostAsync(client, await SubmitIdAsync(client));

        Assert.Equal(snapshot, await secondRead.Content.ReadAsStringAsync(_ct));
        var oldCitation = RecommendedInstruments(JsonDocument.Parse(snapshot).RootElement)["VBIAX"][0];
        var newCitation = RecommendedInstruments(await fresh.Content.ReadFromJsonAsync<JsonElement>(_ct))["VBIAX"][0];
        Assert.NotEqual(newDocumentId, oldCitation.GetProperty("document").GetProperty("id").GetGuid());
        Assert.Equal(newDocumentId, newCitation.GetProperty("document").GetProperty("id").GetGuid());
        Assert.Equal("The Fund seeks a revised synthetic objective.", newCitation.GetProperty("excerpt").GetString());
    }

    [Fact]
    public async Task OtherUser_PostAndGet_Return404WithoutExcerpts()
    {
        await using var factory = await FactoryAsync();
        await UploadAsync(factory, "VBIAX", Prospectus("VBIAX"));
        using var owner = await SignedInAsync(factory, _ct);
        using var other = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(owner);
        using var created = await PostAsync(owner, assessmentId);

        using var foreignRead = await other.GetAsync(Uri(assessmentId), _ct);
        using var foreignCreate = await PostAsync(other, assessmentId);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (foreignRead.StatusCode, foreignCreate.StatusCode));
        Assert.DoesNotContain("synthetic", await foreignRead.Content.ReadAsStringAsync(_ct), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("synthetic", await foreignCreate.Content.ReadAsStringAsync(_ct), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAndGet_WithCitations_EveryLogLevelContainsNoExcerptText()
    {
        await using var factory = await FactoryAsync(builder =>
        {
            builder.UseSetting("Logging:LogLevel:Default", "Trace");
            builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Trace");
            builder.ConfigureTestServices(services => services.AddLogging(logging => logging.AddFakeLogging()));
        });
        await UploadAsync(factory, "VBIAX", Prospectus("VBIAX"));
        using var client = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(client);

        using var created = await PostAsync(client, assessmentId);
        using var read = await client.GetAsync(Uri(assessmentId), _ct);

        Assert.Contains(RiskSentence, await read.Content.ReadAsStringAsync(_ct), StringComparison.Ordinal);
        var logs = factory.Services.GetFakeLogCollector().GetSnapshot();
        Assert.Contains(logs, record => record.Message.Contains("Recommendation", StringComparison.Ordinal));
        Assert.All(logs, record =>
        {
            var text = $"{record.Message} {record.Exception}";
            Assert.DoesNotContain(RiskSentence, text, StringComparison.Ordinal);
            Assert.DoesNotContain("synthetic growth", text, StringComparison.Ordinal);
        });
    }

    /// <summary>Invented text only (ADR-0007): a one-sentence objective and a Principal Risks section longer than 500 characters.</summary>
    private static byte[] Prospectus(string ticker, bool withRisks = true, string? objective = null)
    {
        List<string> lines =
        [
            $"Example {ticker} Fund", "Summary Prospectus",
            "Investment Objective", objective ?? $"The Fund seeks synthetic growth for {ticker}.",
            "Fees and Expenses", "This table describes the fees you may pay.",
        ];
        if (withRisks)
        {
            lines.Add("Principal Risks");
            lines.AddRange(Enumerable.Range(1, 12).Select(n => $"{RiskSentence} {n} describes how the Fund could lose money."));
        }

        lines.AddRange(["Tax Information", "Distributions may be taxable."]);
        return SyntheticProspectusPdf.Build(lines);
    }

    private static Dictionary<string, JsonElement[]> RecommendedInstruments(JsonElement body) =>
        body.GetProperty("shortlist").EnumerateArray().Prepend(body.GetProperty("primary"))
            .ToDictionary(r => r.GetProperty("instrument").GetProperty("ticker").GetString()!, r => r.GetProperty("citations").EnumerateArray().ToArray());

    private async Task<VestAlignApiFactory> FactoryAsync(Action<IWebHostBuilder>? configure = null) =>
        EntraTokens.CreateFactory(await TestDatabase.CreateAsync(postgres.ConnectionString, _ct), builder =>
        {
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now)));
            configure?.Invoke(builder);
        });

    /// <summary>Uploads as an admin and returns the new document id.</summary>
    private async Task<Guid> UploadAsync(VestAlignApiFactory factory, string ticker, byte[] pdf)
    {
        using var admin = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(DevIdentities.Admin.ObjectId, role: AuthorizationPolicies.CatalogAdminRole));
        var file = new ByteArrayContent(pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        using var form = new MultipartFormDataContent { { file, "file", "prospectus.pdf" } };
        using var response = await admin.PostAsync(new Uri($"/api/v1/admin/instruments/{ticker}/prospectus", UriKind.Relative), form, _ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("documentId").GetGuid();
    }

    private static Uri Uri(Guid assessmentId) => new($"/api/v1/assessments/{assessmentId}/recommendation", UriKind.Relative);

    private Task<HttpResponseMessage> PostAsync(HttpClient client, Guid assessmentId) => client.PostAsync(Uri(assessmentId), null, _ct);

    private async Task<Guid> SubmitIdAsync(HttpClient client) =>
        (await SubmitCreatedAsync(client, Balanced, _ct)).GetProperty("id").GetGuid();
}
