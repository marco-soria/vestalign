using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using VestAlign.Domain.Suitability;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// With the Production log levels (appsettings.json), creating an assessment and a recommendation logs no answers,
// scores, narrative or excerpt text, and no request line with a path or query string at Information or above.
public sealed class ProductionLoggingPrivacyTests(PostgresFixture postgres)
{
    // Option codes of three characters or fewer ("A", "NO") are too short to search for without false hits.
    private const int MinSearchableLength = 4;

    // Response strings this long are sentences (narrative, reasons, excerpts), not codes or ids.
    private const int MinSentenceLength = 40;

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAssessmentAndRecommendation_ProductionLevels_LogNoPersonalTextAndNoRequestLines()
    {
        await using var factory = EntraTokens.CreateFactory(postgres.ConnectionString, builder =>
        {
            EntraTokens.UseEnvironment(builder, "Production");
            builder.ConfigureTestServices(services => services.AddLogging(logging => logging.AddFakeLogging()));
        });
        using var client = await SignedInAsync(factory, _ct);
        var assessment = await SubmitCreatedAsync(client, Balanced, _ct);
        var assessmentId = assessment.GetProperty("id").GetGuid();
        using var created = await client.PostAsync(
            new Uri($"/api/v1/assessments/{assessmentId}/recommendation?probe=query-value", UriKind.Relative), null, _ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var recommendation = JsonSerializer.Deserialize<JsonElement>(await created.Content.ReadAsStringAsync(_ct));

        var logs = factory.Services.GetFakeLogCollector().GetSnapshot();
        var codes = SuitabilityPolicies.V1.Questions
            .SelectMany(q => q.Options.Select(o => o.Code.Value).Prepend(q.Code.Value))
            .Where(code => code.Length >= MinSearchableLength)
            .Distinct()
            .ToList();
        var sentences = Strings(recommendation).Concat(Strings(assessment))
            .Where(s => s.Length >= MinSentenceLength)
            .Distinct()
            .ToList();

        Assert.NotEmpty(logs);
        Assert.NotEmpty(sentences);
        Assert.DoesNotContain(logs, record => record.Level < LogLevel.Information);
        Assert.All(logs, record =>
        {
            var text = $"{record.Message} {record.Exception}";
            Assert.DoesNotContain(codes, code => text.Contains(code, StringComparison.Ordinal));
            Assert.DoesNotContain(sentences, sentence => text.Contains(sentence, StringComparison.Ordinal));
            Assert.DoesNotContain(record.StructuredState ?? [], pair =>
                pair.Key.Contains("Score", StringComparison.OrdinalIgnoreCase)
                || pair.Key.Contains("Answer", StringComparison.OrdinalIgnoreCase));
            // Request lines (the hosting and routing logs) stay below Information in Production.
            Assert.DoesNotContain("/api/v1/", text, StringComparison.Ordinal);
            Assert.DoesNotContain("query-value", text, StringComparison.Ordinal);
        });
    }

    private static IEnumerable<string> Strings(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => [element.GetString()!],
        JsonValueKind.Object => element.EnumerateObject().SelectMany(p => Strings(p.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Strings),
        _ => [],
    };
}
