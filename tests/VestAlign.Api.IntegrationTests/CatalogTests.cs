using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;

namespace VestAlign.Api.IntegrationTests;

// GET /api/v1/instruments and /api/v1/instruments/{ticker} over the catalog imported at startup. The catalog is shared
// reference data, not user-owned, so there is no ownership-isolation case: every signed-in user reads the same rows.
public sealed class CatalogTests(PostgresFixture postgres)
{
    private const string InstrumentsPath = "/api/v1/instruments";
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_Defaults_ReturnsEveryActiveInstrumentByTickerWithAttributionAndDisclaimer()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = SignedIn(factory);

        var body = await GetJsonAsync(client, "?pageSize=50");

        var expected = CatalogManifests.Shipped().Instruments.Select(i => i.Ticker).Order(StringComparer.Ordinal);
        Assert.Equal(expected, Tickers(body));
        Assert.Equal(37, body.GetProperty("totalCount").GetInt32());
        Assert.Equal("2026-12-05", body.GetProperty("snapshotDate").GetString());
        Assert.Equal(CatalogAttribution.For(CatalogManifests.ShippedDate), body.GetProperty("attribution").GetString());
        Assert.Equal(Disclaimer.Text, body.GetProperty("disclaimer").GetString());
    }

    [Fact]
    public async Task List_AssetClassAndMaxRiskLevel_ReturnsOnlyMatches()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = SignedIn(factory);

        var body = await GetJsonAsync(client, "?assetClass=FixedIncome&maxRiskLevel=1");

        Assert.Equal(["BSV", "VGSH", "VTIP"], Tickers(body));
        var first = body.GetProperty("items")[0];
        Assert.Equal(("Etf", "FixedIncome", 1, true),
            (first.GetProperty("vehicle").GetString(), first.GetProperty("assetClass").GetString(),
             first.GetProperty("riskLevel").GetInt32(), first.GetProperty("isActive").GetBoolean()));
    }

    [Fact]
    public async Task List_ActiveFalse_ReturnsNoneWhileEveryInstrumentIsActive()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = SignedIn(factory);

        var body = await GetJsonAsync(client, "?active=false");

        Assert.Equal(0, body.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("-expenseRatio")]
    [InlineData("riskLevel")]
    public async Task List_SortedPages_FollowSortFieldThenTickerInTheSameDirection(string sort)
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = SignedIn(factory);
        var shipped = CatalogManifests.Shipped().Instruments;
        var expected = sort == "riskLevel"
            ? shipped.OrderBy(i => i.VanguardRiskLevel).ThenBy(i => i.Ticker, StringComparer.Ordinal)
            : shipped.OrderByDescending(i => i.ExpenseRatioPercent).ThenByDescending(i => i.Ticker, StringComparer.Ordinal);

        var all = Tickers(await GetJsonAsync(client, $"?pageSize=50&sort={sort}"));
        var pageThree = Tickers(await GetJsonAsync(client, $"?page=3&pageSize=5&sort={sort}"));

        Assert.Equal(expected.Select(i => i.Ticker), all);
        Assert.Equal(all.Skip(10).Take(5), pageThree);
    }

    [Theory]
    [InlineData("?sort=name", "sort")]
    [InlineData("?assetClass=Bonds", "assetClass")]
    [InlineData("?maxRiskLevel=6", "maxRiskLevel")]
    public async Task List_InvalidCriterion_Returns400ValidationFailed(string query, string field)
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = SignedIn(factory);

        using var response = await client.GetAsync(new Uri(InstrumentsPath + query, UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);
        Assert.Equal("Validation.Failed", problem.GetProperty("code").GetString());
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Get_SpotTickers_ReturnTheManifestValuesAndPolicyHorizon()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = SignedIn(factory);

        var vbiax = await GetJsonAsync(client, "/VBIAX");
        var vthrx = await GetJsonAsync(client, "/VTHRX");
        var vti = await GetJsonAsync(client, "/VTI");

        Assert.Equal((0.07m, 3, 60m, "ModerateAllocation", 5),
            (vbiax.GetProperty("expenseRatioPercent").GetDecimal(), vbiax.GetProperty("riskLevel").GetInt32(),
             vbiax.GetProperty("equitySharePercent").GetDecimal(), vbiax.GetProperty("horizonClass").GetString(),
             vbiax.GetProperty("minimumHorizonYears").GetInt32()));
        Assert.Equal((2030, JsonValueKind.Null),
            (vthrx.GetProperty("targetYear").GetInt32(), vthrx.GetProperty("minimumHorizonYears").ValueKind));
        Assert.Equal(("Etf", 0, 4, 5),
            (vti.GetProperty("vehicle").GetString(), vti.GetProperty("minimumInitialInvestmentUsd").GetInt32(),
             vti.GetProperty("riskLevel").GetInt32(), vti.GetProperty("minimumHorizonYears").GetInt32()));
        Assert.Equal(
            CatalogManifests.Shipped().Instruments.Single(i => i.Ticker == "VBIAX").SummaryProspectusUrl,
            vbiax.GetProperty("summaryProspectusUrl").GetString());
        Assert.Equal("2026-12-05", vbiax.GetProperty("snapshotDate").GetString());
        Assert.Equal(CatalogAttribution.For(CatalogManifests.ShippedDate), vbiax.GetProperty("attribution").GetString());
        Assert.Equal(Disclaimer.Text, vbiax.GetProperty("disclaimer").GetString());
    }

    [Theory]
    [InlineData("VTSAX")]
    [InlineData("vbiax")]
    public async Task Get_UnknownTicker_Returns404InstrumentNotFound(string ticker)
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = SignedIn(factory);

        using var response = await client.GetAsync(new Uri($"{InstrumentsPath}/{ticker}", UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Instrument.NotFound", (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("/VBIAX")]
    public async Task Catalog_NoToken_Returns401(string path)
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(InstrumentsPath + path, UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Signed in but never provisioned through POST /me: the catalog needs a token, not a user row.
    private static HttpClient SignedIn(VestAlignApiFactory factory) =>
        EntraTokens.CreateClient(factory, EntraTokens.CreateToken(Guid.NewGuid().ToString()));

    private async Task<JsonElement> GetJsonAsync(HttpClient client, string suffix) =>
        await client.GetFromJsonAsync<JsonElement>(new Uri(InstrumentsPath + suffix, UriKind.Relative), _ct);

    private static string[] Tickers(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("ticker").GetString()!)];
}
