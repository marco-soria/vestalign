using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace VestAlign.Api.IntegrationTests;

// GET /api/v1/questionnaire: questionnaire v1 with its wording, never points.
public sealed class QuestionnaireTests(PostgresFixture postgres)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetQuestionnaire_NoToken_Returns401()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(AssessmentApi.QuestionnaireUri, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetQuestionnaire_SignedIn_ReturnsV1SectionsQuestionsAndWording()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await AssessmentApi.SignedInAsync(factory, _ct, provisioned: false);

        var questionnaire = await client.GetFromJsonAsync<JsonElement>(AssessmentApi.QuestionnaireUri, _ct);

        Assert.Equal(1, questionnaire.GetProperty("policyVersion").GetInt32());
        var sections = questionnaire.GetProperty("sections").EnumerateArray().ToList();
        Assert.Equal(
            [("Capacity", "Your financial situation"), ("Tolerance", "Your attitude to risk")],
            sections.Select(s => (s.GetProperty("axis").GetString(), s.GetProperty("title").GetString())));
        var questions = sections.SelectMany(s => s.GetProperty("questions").EnumerateArray()).ToList();
        Assert.Equal(
            ["C1_HORIZON", "C2_EMERGENCY_FUND", "C3_SHARE_OF_ASSETS", "C4_INCOME_STABILITY", "C5_LIQUIDITY_NEED",
             "T1_DRAWDOWN_REACTION", "T2_PRIMARY_GOAL", "T3_RANGE_CHOICE", "T4_LOSS_EXPERIENCE", "T5_KNOWLEDGE"],
            questions.Select(q => q.GetProperty("code").GetString()));
        var range = questions[7];
        Assert.Equal(
            "Which one-year range of results would you accept? These ranges are hypothetical illustrations, not forecasts.",
            range.GetProperty("text").GetString());
        Assert.Equal(
            [("A", "Best +6%, worst −2%"), ("B", "Best +12%, worst −8%"), ("C", "Best +20%, worst −16%"), ("D", "Best +30%, worst −28%")],
            range.GetProperty("options").EnumerateArray().Select(o => (o.GetProperty("code").GetString(), o.GetProperty("label").GetString())));
    }

    [Fact]
    public async Task GetQuestionnaire_AnyLevel_HasNoPointsProperty()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await AssessmentApi.SignedInAsync(factory, _ct, provisioned: false);

        var questionnaire = await client.GetFromJsonAsync<JsonElement>(AssessmentApi.QuestionnaireUri, _ct);

        Assert.DoesNotContain(PropertyNames(questionnaire), name => name.Contains("point", StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<string> PropertyNames(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(p => PropertyNames(p.Value).Prepend(p.Name)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(PropertyNames),
        _ => [],
    };
}
