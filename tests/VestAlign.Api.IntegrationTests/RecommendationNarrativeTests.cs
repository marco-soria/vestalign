using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VestAlign.Infrastructure.Persistence;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// The template narrative of POST and GET /api/v1/assessments/{id}/recommendation (Brief #19) and its precomputed context
// paragraph (ADR-0010). The only test that reads the real embedded catalog; its text is the owner's and never asserted.
public sealed class RecommendationNarrativeTests(PostgresFixture postgres)
{
    private const string BeforeNarrative = "20261207144422_AddEmbeddings";

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAndGet_Balanced_ReturnTheSameNarrativeWithTheReviewedContext()
    {
        await using var factory = Factory(postgres.ConnectionString);
        using var client = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(client);

        using var created = await client.PostAsync(Uri(assessmentId), null, _ct);
        using var read = await client.GetAsync(Uri(assessmentId), _ct);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.OK), (created.StatusCode, read.StatusCode));
        var createdNarrative = (await created.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("narrative");
        var readNarrative = (await read.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("narrative");
        Assert.Equal(createdNarrative.GetRawText(), readNarrative.GetRawText());
        Assert.Equal(1, readNarrative.GetProperty("templateVersion").GetInt32());
        var context = readNarrative.GetProperty("context");
        Assert.Equal(["text", "model", "catalogVersion", "reviewedOn"], context.EnumerateObject().Select(p => p.Name));
        Assert.False(string.IsNullOrWhiteSpace(context.GetProperty("text").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(context.GetProperty("model").GetString()));
        Assert.True(context.GetProperty("catalogVersion").GetInt32() >= 1);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", context.GetProperty("reviewedOn").GetString());
        Assert.Equal(
            [
                "Your risk profile is Balanced for a horizon of 6 to 10 years. Your capacity to take risk and your tolerance for risk point to the same level.",
                "26 of 37 funds in the catalog snapshot of 2026-12-05 are eligible for this profile. The primary pick is Vanguard Balanced Index Fund Admiral Shares (VBIAX): among the eligible funds, its stock share of 60% is the closest to your target of 60%. The shortlist adds 5 more funds to compare; each one shows why it was listed.",
            ],
            Strings(readNarrative.GetProperty("paragraphs")));
    }

    [Fact]
    public async Task OtherUser_Get_Returns404WithoutTheNarrative()
    {
        await using var factory = Factory(postgres.ConnectionString);
        using var owner = await SignedInAsync(factory, _ct);
        using var other = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(owner);
        using var created = await owner.PostAsync(Uri(assessmentId), null, _ct);

        using var foreign = await other.GetAsync(Uri(assessmentId), _ct);

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.DoesNotContain("Your risk profile", await foreign.Content.ReadAsStringAsync(_ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Migration_RecommendationCreatedBefore_ReadsWithVersionOneAndAnUnchangedSnapshot()
    {
        var connectionString = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using var factory = Factory(connectionString);
        using var client = await SignedInAsync(factory, _ct);
        var assessmentId = await SubmitIdAsync(client);
        using var created = await client.PostAsync(Uri(assessmentId), null, _ct);
        var before = await created.Content.ReadAsStringAsync(_ct);
        const string Details = "SELECT ('x' || left(md5(details::text), 15))::bit(60)::bigint FROM vestalign.recommendations";
        var detailsHash = await TestDatabase.ScalarAsync(connectionString, Details, _ct);

        // Back to the schema without the column, so the stored row is one created before the narrative; then forward.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var migrator = scope.ServiceProvider.GetRequiredService<VestAlignDbContext>().GetInfrastructure().GetRequiredService<IMigrator>();
            await migrator.MigrateAsync(BeforeNarrative, _ct);
            Assert.Equal(0, await ColumnCountAsync(connectionString));
            await migrator.MigrateAsync(cancellationToken: _ct);
        }

        using var read = await client.GetAsync(Uri(assessmentId), _ct);

        Assert.Equal(before, await read.Content.ReadAsStringAsync(_ct));
        Assert.Equal(detailsHash, await TestDatabase.ScalarAsync(connectionString, Details, _ct));
        Assert.Equal(1, await TestDatabase.ScalarAsync(
            connectionString, "SELECT narrative_template_version FROM vestalign.recommendations", _ct));
        Assert.Equal(0, await TestDatabase.ScalarAsync(connectionString, """
            SELECT count(*) FROM information_schema.columns
            WHERE table_schema = 'vestalign' AND table_name = 'recommendations'
              AND column_name = 'narrative_template_version' AND column_default IS NOT NULL
            """, _ct));
    }

    private Task<long> ColumnCountAsync(string connectionString) => TestDatabase.ScalarAsync(connectionString, """
        SELECT count(*) FROM information_schema.columns
        WHERE table_schema = 'vestalign' AND table_name = 'recommendations' AND column_name = 'narrative_template_version'
        """, _ct);

    private static VestAlignApiFactory Factory(string connectionString) =>
        EntraTokens.CreateFactory(connectionString, builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero)))));

    private static Uri Uri(Guid assessmentId) => new($"/api/v1/assessments/{assessmentId}/recommendation", UriKind.Relative);

    private async Task<Guid> SubmitIdAsync(HttpClient client) =>
        (await SubmitCreatedAsync(client, Balanced, _ct)).GetProperty("id").GetGuid();
}
