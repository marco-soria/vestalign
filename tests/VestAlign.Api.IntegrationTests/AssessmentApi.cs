using System.Net.Http.Json;
using System.Text.Json;
using VestAlign.Domain.Suitability;

namespace VestAlign.Api.IntegrationTests;

/// <summary>Builds signed-in clients and questionnaire submissions for the assessment tests.</summary>
internal static class AssessmentApi
{
    public static readonly Uri QuestionnaireUri = new("/api/v1/questionnaire", UriKind.Relative);
    public static readonly Uri AssessmentsUri = new("/api/v1/assessments", UriKind.Relative);
    public static readonly Uri CurrentUri = new("/api/v1/assessments/current", UriKind.Relative);
    private static readonly Uri MeUri = new("/api/v1/me", UriKind.Relative);

    /// <summary>Balanced, no caps; "P10 tolerance at 50" of the Brief #8 persona table.</summary>
    public const string Balanced = "Y6_10 M3_6 P25_50 VARIABLE NO / HOLD GROWTH_AND_INCOME C NO_SUCH_FALL NONE";

    /// <summary>A client with its own new identity; provisioned through POST /api/v1/me unless told otherwise.</summary>
    public static async Task<HttpClient> SignedInAsync(VestAlignApiFactory factory, CancellationToken ct, bool provisioned = true)
    {
        var client = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(Guid.NewGuid().ToString()));
        if (provisioned)
        {
            using var response = await client.PostAsync(MeUri, null, ct);
            response.EnsureSuccessStatusCode();
        }

        return client;
    }

    /// <summary>Answers in policy question order from option codes, as the persona table writes them ("/" ignored).</summary>
    public static List<object> Answers(string options) =>
        [
            .. SuitabilityPolicies.V1.Questions.Zip(
                options.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(c => c != "/"),
                (q, o) => (object)new { questionCode = q.Code.Value, optionCode = o }),
        ];

    public static Task<HttpResponseMessage> SubmitAsync(HttpClient client, IEnumerable<object> answers, CancellationToken ct, int policyVersion = 1) =>
        client.PostAsJsonAsync(AssessmentsUri, new { policyVersion, answers }, ct);

    public static Task<HttpResponseMessage> SubmitAsync(HttpClient client, string options, CancellationToken ct) =>
        SubmitAsync(client, Answers(options), ct);

    /// <summary>Submits and returns the created assessment; fails the test unless 201.</summary>
    public static async Task<JsonElement> SubmitCreatedAsync(HttpClient client, string options, CancellationToken ct)
    {
        using var response = await SubmitAsync(client, options, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(ct);
    }

    public static string[] Strings(JsonElement array) => [.. array.EnumerateArray().Select(e => e.GetString()!)];
}
