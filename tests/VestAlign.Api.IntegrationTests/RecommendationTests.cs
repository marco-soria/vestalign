using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VestAlign.Api.Authentication;
using VestAlign.Domain.Common;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// POST and GET /api/v1/assessments/{id}/recommendation against the shipped seed, with the clock in 2026.
public sealed class RecommendationTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    // Golden cases of docs/planning-baseline.md section 5, through personas whose profile and band match each case:
    // P05, P08, P10 and P02 of Brief #8, plus a new Conservative 1-2 year persona (tolerance 0, horizon cap Moderate).
    public static TheoryData<string, string, string, string?, string[]> GoldenCases => new()
    {
        { "Y1_2 GT6 LT25 VERY_STABLE NO / SELL_ALL PRESERVE A NEVER_INVESTED NONE", "Conservative", "Y1_2", null, ["BSV", "VTIP", "VUSXX"] },
        { "Y6_10 GT6 LT25 STABLE MORE_THAN_HALF / HOLD GROWTH_AND_INCOME C YES_HELD GOOD", "Conservative", "Y6_10", "VASIX", ["BND", "VGIT", "VTINX", "BSV", "VTIP"] },
        { "Y3_5 M3_6 P25_50 STABLE NO / SELL_SOME GROWTH_AND_INCOME B NO_SUCH_FALL BASIC", "Moderate", "Y3_5", "VSCGX", ["VTHRX", "VWINX", "BND", "VGIT", "VTINX"] },
        { Balanced, "Balanced", "Y6_10", "VBIAX", ["VOO", "VTV", "VUG", "VT", "VASGX"] },
        { "GT20 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED", "AggressiveGrowth", "GT20", "VASGX", ["VEA", "VOO", "VTV", "VUG", "VT"] },
    };

    [Theory]
    [MemberData(nameof(GoldenCases))]
    public async Task Create_GoldenPersona_Returns201WithBaselinePrimaryAndShortlist(
        string answers, string profile, string band, string? primary, string[] shortlist)
    {
        await using var factory = Factory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(client, answers);

        using var response = await PostAsync(client, assessmentId);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/v1/assessments/{assessmentId}/recommendation", response.Headers.Location?.OriginalString);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);
        Assert.Equal((profile, band), (body.GetProperty("profile").GetProperty("level").GetString(), body.GetProperty("profile").GetProperty("horizonBand").GetString()));
        Assert.Equal(primary, body.GetProperty("primary") is { ValueKind: JsonValueKind.Object } p ? p.GetProperty("instrument").GetProperty("ticker").GetString() : null);
        Assert.Equal(shortlist, Tickers(body.GetProperty("shortlist")));
        Assert.Equal(primary is null ? ["Notice.NoPrimaryPick"] : [], Strings(body.GetProperty("notices")));
    }

    [Fact]
    public async Task Create_Response_CarriesCodesVersionsCountsAttributionAndDisclaimer()
    {
        await using var factory = Factory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(client, Balanced);

        using var response = await PostAsync(client, assessmentId);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);

        Assert.Equal(assessmentId, body.GetProperty("assessmentId").GetGuid());
        Assert.Equal(2026, body.GetProperty("evaluationYear").GetInt32());
        Assert.Equal((1, 1), (body.GetProperty("policyVersions").GetProperty("suitability").GetInt32(), body.GetProperty("policyVersions").GetProperty("catalog").GetInt32()));
        Assert.Equal("2026-12-05", body.GetProperty("catalogSnapshotDate").GetString());
        Assert.Equal(37, body.GetProperty("counts").GetProperty("evaluated").GetInt32());
        Assert.Equal(37, body.GetProperty("outcomes").GetArrayLength());
        Assert.Equal(Disclaimer.Text, body.GetProperty("disclaimer").GetString());
        Assert.StartsWith("Fund data: public Vanguard information as of 2026-12-05.", body.GetProperty("attribution").GetString(), StringComparison.Ordinal);
        var primaryReason = body.GetProperty("primary").GetProperty("reasons")[0];
        Assert.Equal("Ranked.EquityShareMatch", primaryReason.GetProperty("code").GetString());
        Assert.Equal("60", primaryReason.GetProperty("parameters").GetProperty("target").GetString());
        var vgt = body.GetProperty("outcomes").EnumerateArray().Single(o => o.GetProperty("ticker").GetString() == "VGT");
        Assert.False(vgt.GetProperty("eligible").GetBoolean());
        Assert.Equal(["Ineligible.RiskAboveProfile", "Ineligible.HorizonTooShort"], vgt.GetProperty("reasons").EnumerateArray().Select(r => r.GetProperty("code").GetString()));
    }

    [Fact]
    public async Task Create_SecondRequest_Returns200WithSameRecommendationAndGetReadsIt()
    {
        await using var factory = Factory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(client, Balanced);
        using var first = await PostAsync(client, assessmentId);
        var created = await first.Content.ReadAsStringAsync(_ct);

        using var second = await PostAsync(client, assessmentId);
        using var read = await client.GetAsync(Uri(assessmentId), _ct);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.OK, HttpStatusCode.OK), (first.StatusCode, second.StatusCode, read.StatusCode));
        Assert.Equal(created, await second.Content.ReadAsStringAsync(_ct));
        Assert.Equal(created, await read.Content.ReadAsStringAsync(_ct));
    }

    [Fact]
    public async Task Create_TwoConcurrentFirstRequests_StoreOneRecommendation()
    {
        await using var factory = Factory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(client, Balanced);

        var responses = await Task.WhenAll(PostAsync(client, assessmentId), PostAsync(client, assessmentId));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Created], responses.Select(r => r.StatusCode).Order());
        var ids = await Task.WhenAll(responses.Select(async r => (await r.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("id").GetGuid()));
        Assert.Single(ids.Distinct());
        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    [Fact]
    public async Task Get_NoneCreated_Returns404RecommendationNotFound()
    {
        await using var factory = Factory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(client, Balanced);

        using var response = await client.GetAsync(Uri(assessmentId), _ct);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Recommendation.NotFound");
    }

    [Fact]
    public async Task Create_UnknownAssessment_Returns404AssessmentNotFound()
    {
        await using var factory = Factory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);

        using var response = await PostAsync(client, Guid.CreateVersion7());

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Assessment.NotFound");
    }

    [Fact]
    public async Task OtherUser_PostAndGet_Return404AndCreateNothing()
    {
        await using var factory = Factory(postgres.ConnectionString);
        using var owner = await SignedInAsync(factory, _ct);
        using var other = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(owner, Balanced);
        using var unread = await other.GetAsync(Uri(assessmentId), _ct);
        using var uncreated = await PostAsync(other, assessmentId);
        using var created = await PostAsync(owner, assessmentId);

        using var foreignRead = await other.GetAsync(Uri(assessmentId), _ct);
        using var foreignCreate = await PostAsync(other, assessmentId);

        await AssertProblemAsync(unread, HttpStatusCode.NotFound, "Recommendation.NotFound");
        await AssertProblemAsync(uncreated, HttpStatusCode.NotFound, "Assessment.NotFound");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        await AssertProblemAsync(foreignRead, HttpStatusCode.NotFound, "Recommendation.NotFound");
        await AssertProblemAsync(foreignCreate, HttpStatusCode.NotFound, "Assessment.NotFound");
    }

    [Fact]
    public async Task Get_AfterRecommendedInstrumentDeactivated_ReturnsUnchangedSnapshotAndNewOnesSkipIt()
    {
        await using var factory = Factory(await TestDatabase.CreateAsync(postgres.ConnectionString, _ct));
        using var client = await SignedInAsync(factory, _ct);
        var before = await SubmitIdAsync(client, Balanced);
        using var created = await PostAsync(client, before);
        var snapshot = await created.Content.ReadAsStringAsync(_ct);
        Assert.Contains("\"VBIAX\"", snapshot, StringComparison.Ordinal);

        await DeactivateAsync(factory, "VBIAX");
        using var read = await client.GetAsync(Uri(before), _ct);
        var after = await SubmitIdAsync(client, Balanced);
        using var fresh = await PostAsync(client, after);

        Assert.Equal(snapshot, await read.Content.ReadAsStringAsync(_ct));
        var body = await fresh.Content.ReadFromJsonAsync<JsonElement>(_ct);
        Assert.Equal("VSMGX", body.GetProperty("primary").GetProperty("instrument").GetProperty("ticker").GetString());
        Assert.Equal((36, 1), (body.GetProperty("counts").GetProperty("evaluated").GetInt32(), body.GetProperty("counts").GetProperty("inactiveSkipped").GetInt32()));
        Assert.DoesNotContain(body.GetProperty("outcomes").EnumerateArray(), o => o.GetProperty("ticker").GetString() == "VBIAX");
    }

    private static VestAlignApiFactory Factory(string connectionString) =>
        EntraTokens.CreateFactory(connectionString, builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now))));

    private static Uri Uri(Guid assessmentId) => new($"/api/v1/assessments/{assessmentId}/recommendation", UriKind.Relative);

    private Task<HttpResponseMessage> PostAsync(HttpClient client, Guid assessmentId) => client.PostAsync(Uri(assessmentId), null, _ct);

    private async Task<Guid> SubmitIdAsync(HttpClient client, string answers) =>
        (await SubmitCreatedAsync(client, answers, _ct)).GetProperty("id").GetGuid();

    private async Task DeactivateAsync(VestAlignApiFactory factory, string ticker)
    {
        using var admin = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(DevIdentities.Admin.ObjectId, role: AuthorizationPolicies.CatalogAdminRole));
        using var detail = await admin.GetAsync(new Uri($"/api/v1/instruments/{ticker}", UriKind.Relative), _ct);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"/api/v1/admin/instruments/{ticker}/deactivate", UriKind.Relative));
        request.Headers.TryAddWithoutValidation("If-Match", detail.Headers.ETag!.Tag);
        using var response = await admin.SendAsync(request, _ct);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
    }

    private static string[] Tickers(JsonElement shortlist) =>
        [.. shortlist.EnumerateArray().Select(s => s.GetProperty("instrument").GetProperty("ticker").GetString()!)];
}
