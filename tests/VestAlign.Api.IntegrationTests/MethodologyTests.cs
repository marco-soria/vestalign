using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using VestAlign.Application.Features.Questionnaire;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Common;
using VestAlign.Domain.Recommendations;
using VestAlign.Domain.Suitability;

namespace VestAlign.Api.IntegrationTests;

// GET /api/v1/methodology: the current policy as published rules, anonymous and cacheable.
public sealed class MethodologyTests(PostgresFixture postgres)
{
    private static readonly Uri Methodology = new("/api/v1/methodology", UriKind.Relative);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetMethodology_Anonymous_Returns200PublicCacheableForOneHour()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Methodology, _ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.Public);
        Assert.Equal(TimeSpan.FromHours(1), response.Headers.CacheControl?.MaxAge);
    }

    [Fact]
    public async Task GetMethodology_Anonymous_EqualsTheCurrentPolicyWithItsWording()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();
        var policy = SuitabilityPolicies.Current;
        var wording = QuestionnaireText.V1;

        var body = await client.GetFromJsonAsync<JsonElement>(Methodology, _ct);

        Assert.Equal(policy.Version, body.GetProperty("policyVersion").GetInt32());
        var scoring = body.GetProperty("scoring");
        Assert.Equal(20, scoring.GetProperty("axisMaximumPoints").GetInt32());
        Assert.Equal(5, scoring.GetProperty("scoreMultiplier").GetInt32());
        Assert.Equal(100, scoring.GetProperty("scoreMaximum").GetInt32());
        Assert.Equal(SuitabilityScorer.NoticeLevelGap, scoring.GetProperty("noticeLevelGap").GetInt32());

        var sections = body.GetProperty("sections").EnumerateArray().ToList();
        Assert.Equal(
            [("Capacity", wording.SectionTitles[Axis.Capacity]), ("Tolerance", wording.SectionTitles[Axis.Tolerance])],
            sections.Select(s => (s.GetProperty("axis").GetString(), s.GetProperty("title").GetString())));
        Assert.Equal(
            policy.Questions.SelectMany(q => q.Options.Select(o =>
                (q.Code.Value, wording.Questions[q.Code.Value].Text, o.Code.Value, wording.Questions[q.Code.Value].Options[o.Code.Value], o.Points))),
            sections.SelectMany(s => s.GetProperty("questions").EnumerateArray()).SelectMany(q => q.GetProperty("options").EnumerateArray().Select(o =>
                (q.GetProperty("code").GetString()!, q.GetProperty("text").GetString()!, o.GetProperty("code").GetString()!,
                 o.GetProperty("label").GetString()!, o.GetProperty("points").GetInt32()))));

        Assert.Equal(
            policy.LevelBands.Select(b => (b.MinScore, b.MaxScore, b.Level.ToString())),
            body.GetProperty("levelBands").EnumerateArray().Select(b =>
                (b.GetProperty("minScore").GetInt32(), b.GetProperty("maxScore").GetInt32(), b.GetProperty("level").GetString()!)));
        Assert.Equal(
            policy.Caps.Select(c => (c.ReasonCode, c.Question.Value, c.Option.Value, c.MaximumLevel.ToString())),
            body.GetProperty("caps").EnumerateArray().Select(c =>
                (c.GetProperty("reasonCode").GetString()!, c.GetProperty("questionCode").GetString()!,
                 c.GetProperty("optionCode").GetString()!, c.GetProperty("maximumLevel").GetString()!)));
        Assert.Equal(
            policy.Parameters.Select(p => (p.Level.ToString(), p.MaxInstrumentRisk.Value, p.TargetEquityShare.Percent)),
            body.GetProperty("parameters").EnumerateArray().Select(p =>
                (p.GetProperty("level").GetString()!, p.GetProperty("maxInstrumentRisk").GetInt32(), p.GetProperty("targetEquityShare").GetDecimal())));
        Assert.Equal(Disclaimer.Text, body.GetProperty("disclaimer").GetString());
    }

    [Fact]
    public async Task GetMethodology_Anonymous_MatchingEqualsThePoliciesAndReasonCodesInCode()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();
        var catalog = CatalogPolicies.Current;
        var citations = CitationPolicies.Current;

        var matching = (await client.GetFromJsonAsync<JsonElement>(Methodology, _ct)).GetProperty("matching");

        Assert.Equal(catalog.Version, matching.GetProperty("catalogPolicyVersion").GetInt32());
        Assert.Equal(
            Enum.GetValues<HorizonClass>().Select(c => (c.ToString(), catalog.MinimumHorizonYears(c))),
            matching.GetProperty("horizonClasses").EnumerateArray().Select(c => (
                c.GetProperty("horizonClass").GetString()!,
                c.GetProperty("minimumYears").ValueKind == JsonValueKind.Null ? (int?)null : c.GetProperty("minimumYears").GetInt32())));
        Assert.Equal("yearsToTargetWithinBand", matching.GetProperty("targetDate").GetProperty("windowRule").GetString());

        var ranking = matching.GetProperty("rankingOrder");
        Assert.Equal(Ranker.PrimaryOrder, AssessmentApi.Strings(ranking.GetProperty("primary")));
        Assert.Equal(Ranker.ShortlistOrder, AssessmentApi.Strings(ranking.GetProperty("shortlist")));
        Assert.Equal(Ranker.ShortlistSize, ranking.GetProperty("shortlistSize").GetInt32());

        var citationPolicy = matching.GetProperty("citationPolicy");
        Assert.Equal(citations.Version, citationPolicy.GetProperty("version").GetInt32());
        Assert.Equal(citations.Sections.Select(s => s.ToString()), AssessmentApi.Strings(citationPolicy.GetProperty("sections")));
        Assert.Equal(citations.ExcerptLimit, citationPolicy.GetProperty("excerptLimit").GetInt32());
        Assert.Equal(ConstantsOf(typeof(Citation)).Where(c => c.StartsWith("Citation.", StringComparison.Ordinal)), AssessmentApi.Strings(citationPolicy.GetProperty("statuses")));

        var reasonCodes = matching.GetProperty("reasonCodes").EnumerateArray().ToList();
        Assert.Equal(ConstantsOf(typeof(RecommendationReasonCodes)), reasonCodes.Select(r => r.GetProperty("code").GetString()!));
        Assert.Equal(
            RecommendationReasonCodes.All.Select(d => string.Join(',', d.Parameters)),
            reasonCodes.Select(r => string.Join(',', AssessmentApi.Strings(r.GetProperty("parameters")))));
    }

    /// <summary>The string constants a type declares, in declaration order.</summary>
    private static IEnumerable<string> ConstantsOf(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!);

    [Fact]
    public async Task OpenApi_DocsEnabled_DescribesGetMethodology()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, docsEnabled: true);
        using var client = factory.CreateClient();

        using var document = JsonDocument.Parse(
            await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), _ct));

        var get = document.RootElement.GetProperty("paths").GetProperty("/api/v1/methodology").GetProperty("get");
        Assert.Equal("GetMethodology", get.GetProperty("operationId").GetString());
        Assert.False(get.GetProperty("responses").TryGetProperty("401", out _));
    }
}
