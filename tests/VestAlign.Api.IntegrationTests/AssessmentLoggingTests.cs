using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using VestAlign.Domain.Suitability;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// Answers are personal financial data: a full submission logs no question or option code (baseline 3.3).
public sealed class AssessmentLoggingTests(PostgresFixture postgres)
{
    // Codes of three characters or fewer ("A", "NO", "LT1") are too short to search for without false hits.
    private const int MinSearchableLength = 4;

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task FullSubmission_EveryLogLevel_ContainsNoAnswerCode()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString, builder =>
        {
            builder.UseSetting("Logging:LogLevel:Default", "Trace");
            builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Trace");
            builder.ConfigureTestServices(services => services.AddLogging(logging => logging.AddFakeLogging()));
        });
        using var client = await SignedInAsync(factory, _ct);
        var answers = "Y11_20 M3_6 P25_50 STABLE LESS_THAN_HALF / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL GOOD";

        using var questionnaire = await client.GetAsync(QuestionnaireUri, _ct);
        var submitted = await SubmitCreatedAsync(client, answers, _ct);
        using var current = await client.GetAsync(CurrentUri, _ct);
        using var invalid = await SubmitAsync(client, Answers(answers).Append(new { questionCode = "T5_KNOWLEDGE", optionCode = "ADVANCED" }), _ct);

        var logs = factory.Services.GetFakeLogCollector().GetSnapshot();
        var codes = SuitabilityPolicies.V1.Questions
            .SelectMany(q => q.Options.Select(o => o.Code.Value).Prepend(q.Code.Value))
            .Where(code => code.Length >= MinSearchableLength)
            .Distinct()
            .ToList();
        Assert.NotEmpty(logs);
        Assert.Contains(logs, record => record.Message.Contains("SubmitAssessmentCommand", StringComparison.Ordinal));
        Assert.All(logs, record =>
        {
            var text = $"{record.Message} {record.Exception}";
            Assert.DoesNotContain(codes, code => text.Contains(code, StringComparison.Ordinal));
        });
    }
}
