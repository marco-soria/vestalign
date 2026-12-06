using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// POST, GET current, GET by id and GET history of /api/v1/assessments. Every caller sees only its own assessments.
public sealed class AssessmentTests(PostgresFixture postgres)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    // Golden personas of Brief #8: answers, then profile, applied caps, binding axis, notice and capacity/tolerance scores.
    public static TheoryData<string, string, string[], string, bool, int, int> Personas => new()
    {
        { "LT1 NONE GT75 NONE_OR_UNCERTAIN MORE_THAN_HALF / SELL_ALL PRESERVE A NEVER_INVESTED NONE", "Conservative", [], "Both", false, 0, 0 },
        { "GT20 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED", "AggressiveGrowth", [], "Both", false, 100, 100 },
        { "Y1_2 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED", "Moderate", ["Cap.HorizonUnderThreeYears"], "Capacity", true, 85, 100 },
        { "GT20 NONE LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED", "Moderate", ["Cap.NoEmergencyFund"], "Capacity", true, 80, 100 },
        { "Y6_10 GT6 LT25 STABLE MORE_THAN_HALF / HOLD GROWTH_AND_INCOME C YES_HELD GOOD", "Conservative", ["Cap.HighLiquidityNeed"], "Capacity", true, 70, 80 },
        { "GT20 GT6 LT25 VERY_STABLE NO / SELL_ALL PRESERVE A NEVER_INVESTED BASIC", "Conservative", [], "Tolerance", false, 100, 5 },
        { "Y11_20 M3_6 P25_50 STABLE LESS_THAN_HALF / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL GOOD", "Balanced", [], "Tolerance", false, 75, 65 },
        { "Y3_5 M3_6 P25_50 STABLE NO / SELL_SOME GROWTH_AND_INCOME B NO_SUCH_FALL BASIC", "Moderate", ["Cap.HorizonUnderSixYears"], "Tolerance", false, 75, 35 },
        { "Y6_10 LT3 GT75 NONE_OR_UNCERTAIN NO / SELL_SOME INCOME B NO_SUCH_FALL BASIC", "Moderate", [], "Both", false, 40, 25 },
        { "Y6_10 M3_6 P25_50 VARIABLE NO / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL NONE", "Balanced", [], "Both", false, 70, 50 },
        { "Y6_10 M3_6 P25_50 STABLE NO / HOLD LONG_TERM_GROWTH D NO_SUCH_FALL GOOD", "AggressiveGrowth", [], "Both", false, 80, 75 },
        { "LT1 LT3 P50_75 VARIABLE NO / BUY_MORE LONG_TERM_GROWTH D NEVER_INVESTED BASIC", "Conservative", ["Cap.HorizonUnderOneYear"], "Capacity", true, 35, 65 },
    };

    [Theory]
    [MemberData(nameof(Personas))]
    public async Task Submit_GoldenPersona_ReturnsTheExpectedProfile(
        string answers, string profile, string[] caps, string binding, bool notice, int capacity, int tolerance)
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);

        var assessment = await SubmitCreatedAsync(client, answers, _ct);

        Assert.Equal(profile, assessment.GetProperty("profile").GetString());
        Assert.Equal(caps, Strings(assessment.GetProperty("appliedCaps")));
        Assert.Equal(binding, assessment.GetProperty("bindingAxis").GetString());
        Assert.Equal(notice ? ["Notice.ToleranceExceedsCapacity"] : [], Strings(assessment.GetProperty("notices")));
        Assert.Equal(
            (capacity, tolerance),
            (assessment.GetProperty("capacity").GetProperty("score").GetInt32(), assessment.GetProperty("tolerance").GetProperty("score").GetInt32()));
    }

    [Fact]
    public async Task Submit_ValidAnswers_Returns201WithLocationAndTheFullAssessment()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);

        using var response = await SubmitAsync(client, Balanced, _ct);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = body.GetProperty("id").GetGuid();
        Assert.Equal($"/api/v1/assessments/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal(
            ["id", "completedAt", "policyVersion", "profile", "capacity", "tolerance", "cappedCapacityLevel", "appliedCaps",
             "bindingAxis", "notices", "horizonBand", "parameters", "answers", "disclaimer"],
            body.EnumerateObject().Select(p => p.Name));
        Assert.Equal((1, "Balanced", "Y6_10"), (body.GetProperty("policyVersion").GetInt32(), body.GetProperty("cappedCapacityLevel").GetString(), body.GetProperty("horizonBand").GetString()));
        Assert.Equal("Balanced", body.GetProperty("capacity").GetProperty("level").GetString());
        Assert.Equal((4, 60m), (body.GetProperty("parameters").GetProperty("maxInstrumentRisk").GetInt32(), body.GetProperty("parameters").GetProperty("targetEquityShare").GetDecimal()));
        var firstAnswer = body.GetProperty("answers")[0];
        Assert.Equal(("C1_HORIZON", "Y6_10"), (firstAnswer.GetProperty("questionCode").GetString(), firstAnswer.GetProperty("optionCode").GetString()));
        Assert.Equal(10, body.GetProperty("answers").GetArrayLength());
        Assert.StartsWith("VestAlign is an educational demonstration.", body.GetProperty("disclaimer").GetString(), StringComparison.Ordinal);
    }

    public static TheoryData<string, string> InvalidAnswers => new()
    {
        { "duplicate", "Answers.Duplicate" },
        { "missing", "Answers.Missing" },
        { "unknownQuestion", "Answers.UnknownQuestion" },
        { "unknownOption", "Answers.UnknownOption" },
    };

    [Theory]
    [MemberData(nameof(InvalidAnswers))]
    public async Task Submit_InvalidAnswers_Returns400WithFieldCodeAndStoresNothing(string kind, string code)
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        var answers = Answers(Balanced);
        object Answer(string question, string option) => new { questionCode = question, optionCode = option };
        var (field, submitted) = kind switch
        {
            "duplicate" => ("answers.T5_KNOWLEDGE", answers.Append(Answer("T5_KNOWLEDGE", "GOOD"))),
            "missing" => ("answers.T5_KNOWLEDGE", answers.Take(9)),
            "unknownQuestion" => ("answers.X1_EXTRA", answers.Append(Answer("X1_EXTRA", "A"))),
            _ => ("answers.T5_KNOWLEDGE", answers.Take(9).Append(Answer("T5_KNOWLEDGE", "GENIUS"))),
        };

        using var response = await SubmitAsync(client, submitted, _ct);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Validation.Failed", problem.GetProperty("code").GetString());
        var error = Assert.Single(problem.GetProperty("errors").EnumerateObject());
        Assert.Equal(field, error.Name);
        Assert.Equal([code], Strings(error.Value));
        using var current = await client.GetAsync(CurrentUri, _ct);
        Assert.Equal(HttpStatusCode.NotFound, current.StatusCode);
    }

    [Fact]
    public async Task Submit_OtherPolicyVersion_Returns409PolicyOutdated()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);

        using var response = await SubmitAsync(client, Answers(Balanced), _ct, policyVersion: 2);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Assessment.PolicyOutdated", (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Submit_NotProvisioned_Returns403NotProvisioned()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct, provisioned: false);

        using var response = await SubmitAsync(client, Balanced, _ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("User.NotProvisioned", (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Submit_NoToken_Returns401()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await SubmitAsync(client, Balanced, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrent_NoneCompleted_Returns404NoneCompleted()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);

        using var response = await client.GetAsync(CurrentUri, _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Assessment.NoneCompleted", (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetCurrent_TwoSubmissions_ReturnsTheLatest()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        await SubmitCreatedAsync(client, Balanced, _ct);
        var latest = await SubmitCreatedAsync(client, "GT20 GT6 LT25 VERY_STABLE NO / BUY_MORE LONG_TERM_GROWTH D YES_HELD ADVANCED", _ct);

        var current = await client.GetFromJsonAsync<JsonElement>(CurrentUri, _ct);

        Assert.Equal(latest.GetProperty("id").GetGuid(), current.GetProperty("id").GetGuid());
        Assert.Equal("AggressiveGrowth", current.GetProperty("profile").GetString());
    }

    [Fact]
    public async Task GetById_Own_ReturnsTheSameAssessmentAsSubmit()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        var submitted = await SubmitCreatedAsync(client, Balanced, _ct);

        var read = await client.GetFromJsonAsync<JsonElement>(new Uri($"{AssessmentsUri}/{submitted.GetProperty("id").GetGuid()}", UriKind.Relative), _ct);

        Assert.Equal(submitted.GetRawText(), read.GetRawText());
    }

    [Fact]
    public async Task GetById_Missing_Returns404NotFound()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);

        using var response = await client.GetAsync(new Uri($"{AssessmentsUri}/{Guid.NewGuid()}", UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Assessment.NotFound", (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Ownership_UserBReadsUserAsAssessment_Gets404AndSeesNothing()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var userA = await SignedInAsync(factory, _ct);
        using var userB = await SignedInAsync(factory, _ct);
        var idA = (await SubmitCreatedAsync(userA, Balanced, _ct)).GetProperty("id").GetGuid();
        var uriA = new Uri($"{AssessmentsUri}/{idA}", UriKind.Relative);

        using var detailB = await userB.GetAsync(uriA, _ct);
        using var currentB = await userB.GetAsync(CurrentUri, _ct);
        var historyB = await userB.GetFromJsonAsync<JsonElement>(AssessmentsUri, _ct);
        using var detailA = await userA.GetAsync(uriA, _ct);

        Assert.Equal(HttpStatusCode.NotFound, detailB.StatusCode);
        Assert.Equal("Assessment.NotFound", (await detailB.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.NotFound, currentB.StatusCode);
        Assert.Equal(0, historyB.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, historyB.GetProperty("items").GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, detailA.StatusCode);
    }

    [Fact]
    public async Task Reads_NotProvisioned_ReturnNothingInsteadOf403()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct, provisioned: false);

        using var current = await client.GetAsync(CurrentUri, _ct);
        var history = await client.GetFromJsonAsync<JsonElement>(AssessmentsUri, _ct);

        Assert.Equal(HttpStatusCode.NotFound, current.StatusCode);
        Assert.Equal(0, history.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task List_25Assessments_ReturnsPagesOf20And5NewestFirst()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        var submitted = new List<Guid>();
        for (var i = 0; i < 25; i++)
        {
            submitted.Add((await SubmitCreatedAsync(client, Balanced, _ct)).GetProperty("id").GetGuid());
        }

        var first = await client.GetFromJsonAsync<JsonElement>(AssessmentsUri, _ct);
        var second = await client.GetFromJsonAsync<JsonElement>(new Uri($"{AssessmentsUri}?page=2", UriKind.Relative), _ct);
        var ascending = await client.GetFromJsonAsync<JsonElement>(new Uri($"{AssessmentsUri}?sort=completedAt&pageSize=50", UriKind.Relative), _ct);

        Assert.Equal((1, 20, 25, 20), Page(first));
        Assert.Equal((2, 20, 25, 5), Page(second));
        Assert.Equal(Enumerable.Reverse(submitted), Ids(first).Concat(Ids(second)));
        Assert.Equal(submitted, Ids(ascending));
        Assert.Equal(
            ["id", "completedAt", "profile", "policyVersion"],
            first.GetProperty("items")[0].EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task List_EqualCompletedAt_PagesByIdWithoutRepeatsOrGaps()
    {
        // Every assessment gets the same completedAt: only the id tie-breaker orders them.
        var frozen = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString, builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(frozen)));
        using var client = await SignedInAsync(factory, _ct);
        var submitted = new List<Guid>();
        for (var i = 0; i < 12; i++)
        {
            submitted.Add((await SubmitCreatedAsync(client, Balanced, _ct)).GetProperty("id").GetGuid());
        }

        var descending = new List<Guid>();
        var ascending = new List<Guid>();
        for (var page = 1; page <= 3; page++)
        {
            descending.AddRange(Ids(await client.GetFromJsonAsync<JsonElement>(new Uri($"{AssessmentsUri}?page={page}&pageSize=5", UriKind.Relative), _ct)));
            ascending.AddRange(Ids(await client.GetFromJsonAsync<JsonElement>(new Uri($"{AssessmentsUri}?page={page}&pageSize=5&sort=completedAt", UriKind.Relative), _ct)));
        }

        Assert.Equal(12, descending.Distinct().Count());
        Assert.Equal(submitted.Order(), descending.Order());
        Assert.Equal(Enumerable.Reverse(ascending), descending);
    }

    [Theory]
    [InlineData("page=0", "page", "Paging.PageInvalid")]
    [InlineData("pageSize=51", "pageSize", "Paging.PageSizeInvalid")]
    [InlineData("sort=profile", "sort", "Paging.SortInvalid")]
    public async Task List_InvalidPaging_Returns400WithFieldCode(string query, string field, string code)
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);

        using var response = await client.GetAsync(new Uri($"{AssessmentsUri}?{query}", UriKind.Relative), _ct);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(_ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal([code], Strings(problem.GetProperty("errors").GetProperty(field)));
    }

    [Fact]
    public async Task RateLimit_AssessmentsPolicy_11thSubmissionInAMinuteIs429()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString, builder =>
            builder.UseSetting("RateLimiting:AssessmentsPerMinute", "10"));
        using var client = await SignedInAsync(factory, _ct);
        var statuses = new List<HttpStatusCode>();

        for (var i = 0; i < 11; i++)
        {
            using var response = await SubmitAsync(client, Balanced, _ct);
            statuses.Add(response.StatusCode);
        }

        Assert.Equal([.. Enumerable.Repeat(HttpStatusCode.Created, 10), HttpStatusCode.TooManyRequests], statuses);
    }

    private static (int Page, int PageSize, int TotalCount, int Items) Page(JsonElement page) =>
        (page.GetProperty("page").GetInt32(), page.GetProperty("pageSize").GetInt32(), page.GetProperty("totalCount").GetInt32(),
         page.GetProperty("items").GetArrayLength());

    private static List<Guid> Ids(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid())];
}
