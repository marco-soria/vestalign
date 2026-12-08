using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using VestAlign.Api.Authentication;
using VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Citations;
using VestAlign.Domain.Embeddings;
using VestAlign.Tests.Shared;
using static VestAlign.Api.IntegrationTests.AssessmentApi;

namespace VestAlign.Api.IntegrationTests;

// Brief #18: similar funds and risk topics over the usable chunks of the Balanced golden case (primary VBIAX; shortlist
// VOO, VTV, VUG, VT, VASGX). Synthetic prospectuses and vectors; the expected results come from a brute-force
// computation in C# (the oracle). Each test runs on its own database.
public sealed class ExplorationTests(PostgresFixture postgres)
{
    private const string RiskSentence = "Synthetic exploration risk sentence";
    private const string StalePrefix = "ffffffffffff";

    // VGT is ineligible for Balanced (risk 5); VIG is deactivated after the recommendation; VYM has only stale vectors;
    // VTV has no document.
    private static readonly string[] Documented = ["VBIAX", "VOO", "VUG", "VT", "VASGX", "VTI", "VIG", "VYM", "VGT"];

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Similar_Oracle_EqualsBruteForceOverEligibleActiveUsableCandidates()
    {
        await using var arranged = await ArrangeAsync();
        await DeactivateAsync(arranged, "VIG");

        foreach (var source in new[] { "VBIAX", "VOO", "VT" })
        {
            var body = await GetOkAsync(arranged, $"similar/{source}");

            var expected = arranged.BruteForceSimilar(source);
            Assert.Equal(expected.Select(e => e.Ticker), Items(body).Select(i => i.GetProperty("ticker").GetString()));
            Assert.Equal(Enumerable.Range(1, expected.Count), Items(body).Select(i => i.GetProperty("rank").GetInt32()));
            Assert.Equal(expected.Select(e => arranged.ExcerptOf(e.ChunkId)), Items(body).Select(i => i.GetProperty("match").GetProperty("excerpt").GetString()));
            Assert.Equal(expected.Select(e => arranged.SectionOf(e.ChunkId)), Items(body).Select(i => i.GetProperty("match").GetProperty("section").GetString()));
            Assert.DoesNotContain(Items(body), i => i.GetProperty("ticker").GetString() is "VGT" or "VIG" or "VYM" or "VTV" || i.GetProperty("ticker").GetString() == source);
            Assert.True(body.GetProperty("sourceHasCurrentEmbeddings").GetBoolean());
            Assert.Equal(arranged.ExpectedExcluded(source), body.GetProperty("excludedWithoutCurrentEmbeddings").GetInt32());
        }
    }

    [Fact]
    public async Task Topic_Oracle_EqualsBruteForceForEveryTopic()
    {
        await using var arranged = await ArrangeAsync();
        await DeactivateAsync(arranged, "VIG");

        foreach (var (topic, index) in RiskTopics.V1.Topics.Select((t, i) => (t.Code, i)))
        {
            var body = await GetOkAsync(arranged, $"topics/{topic}");

            var expected = arranged.BruteForceTopic(index);
            Assert.Equal(5, expected.Count);
            Assert.Equal(expected.Select(e => e.Ticker), Items(body).Select(i => i.GetProperty("ticker").GetString()));
            Assert.Equal(expected.Select(e => arranged.ExcerptOf(e.ChunkId)), Items(body).Select(i => i.GetProperty("match").GetProperty("excerpt").GetString()));
            Assert.Equal(topic, body.GetProperty("topic").GetString());
            Assert.Equal(arranged.ExpectedExcluded(null), body.GetProperty("excludedWithoutCurrentEmbeddings").GetInt32());
        }
    }

    [Fact]
    public async Task Similar_TiedCandidates_BreakTiesByTicker()
    {
        // The source and every chunk of VUG, VT and VASGX get the same vector: three candidates at distance 0.
        await using var arranged = await ArrangeAsync(chunk => chunk.Id.Ticker.Value is "VBIAX" or "VUG" or "VT" or "VASGX" ? EmbeddingSeeds.Axis(3) : null);

        Assert.Equal(["VASGX", "VT", "VUG"], await TickersAsync(arranged, "similar/VBIAX"));
    }

    [Fact]
    public async Task Responses_RolesHeadersVersionsAndNoNumbers()
    {
        await using var arranged = await ArrangeAsync();

        using var similar = await arranged.Client.GetAsync(arranged.Uri("similar/VBIAX"), _ct);
        using var topic = await arranged.Client.GetAsync(arranged.Uri("topics/Currency"), _ct);
        using var topics = await arranged.Client.GetAsync(new Uri("/api/v1/risk-topics", UriKind.Relative), _ct);

        foreach (var response in new[] { similar, topic })
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal((true, true), (response.Headers.CacheControl!.Private, response.Headers.CacheControl.NoStore));
            var json = await response.Content.ReadAsStringAsync(_ct);
            Assert.DoesNotContain("distance", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("score", json, StringComparison.OrdinalIgnoreCase);
            var body = JsonDocument.Parse(json).RootElement;
            Assert.Equal((EmbeddingSeeds.Model, 1, 1), (body.GetProperty("model").GetString(),
                body.GetProperty("chunkingPolicyVersion").GetInt32(), body.GetProperty("riskTopicsVersion").GetInt32()));
            Assert.Equal(Citation.Attribution, body.GetProperty("attribution").GetString());
            Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("disclaimer").GetString()));
            Assert.All(Items(body), i => Assert.Equal(
                i.GetProperty("ticker").GetString() switch { "VBIAX" => "Primary", "VOO" or "VUG" or "VT" or "VASGX" => "Shortlist", _ => "None" },
                i.GetProperty("role").GetString()));
            Assert.All(Items(body), i => Assert.False(string.IsNullOrWhiteSpace(i.GetProperty("name").GetString())));
        }

        var source = (await similar.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("source");
        Assert.Equal(("VBIAX", "Primary"), (source.GetProperty("ticker").GetString(), source.GetProperty("role").GetString()));
        var list = await topics.Content.ReadFromJsonAsync<JsonElement>(_ct);
        Assert.Equal(1, list.GetProperty("version").GetInt32());
        Assert.Equal(RiskTopics.V1.Topics.Select(t => t.Code), Strings(list.GetProperty("codes")));
    }

    [Fact]
    public async Task Similar_SourceWithoutCurrentEmbeddings_200WithFlagFalseAndNoItems()
    {
        await using var arranged = await ArrangeAsync();

        var body = await GetOkAsync(arranged, "similar/VTV");

        Assert.False(body.GetProperty("sourceHasCurrentEmbeddings").GetBoolean());
        Assert.Empty(Items(body));
    }

    [Fact]
    public async Task Similar_SourceDeactivatedAfterTheRecommendation_StillWorksWithTheSnapshotName()
    {
        await using var arranged = await ArrangeAsync();
        var snapshotName = arranged.Recommendation.GetProperty("primary").GetProperty("instrument").GetProperty("name").GetString();
        await DeactivateAsync(arranged, "VBIAX");

        var body = await GetOkAsync(arranged, "similar/VBIAX");

        Assert.Equal(snapshotName, body.GetProperty("source").GetProperty("name").GetString());
        Assert.True(body.GetProperty("sourceHasCurrentEmbeddings").GetBoolean());
        Assert.NotEmpty(Items(body));
    }

    [Fact]
    public async Task NotFound_ForeignAssessmentUnknownTopicTickerNotRecommendedOrNoRecommendation()
    {
        await using var arranged = await ArrangeAsync();
        using var other = await SignedInAsync(arranged.Factory, _ct);
        var withoutRecommendation = (await SubmitCreatedAsync(arranged.Client, Balanced, _ct)).GetProperty("id").GetGuid();

        await AssertProblemAsync(other, arranged.Uri("similar/VBIAX"), "Recommendation.NotFound");
        await AssertProblemAsync(other, arranged.Uri("topics/Credit"), "Recommendation.NotFound");
        await AssertProblemAsync(arranged.Client, arranged.Uri("topics/Unknown"), "RiskTopic.NotFound");
        await AssertProblemAsync(arranged.Client, arranged.Uri("similar/VTI"), "Exploration.InstrumentNotRecommended");
        await AssertProblemAsync(arranged.Client, arranged.Uri("similar/VGT"), "Exploration.InstrumentNotRecommended");
        await AssertProblemAsync(arranged.Client,
            new Uri($"/api/v1/assessments/{withoutRecommendation}/recommendation/similar/VBIAX", UriKind.Relative), "Recommendation.NotFound");
    }

    [Fact]
    public async Task Exploring_StoredRecommendationByteIdenticalAndNoExcerptInLogs()
    {
        await using var arranged = await ArrangeAsync(logs: true);
        var before = await arranged.Client.GetStringAsync(arranged.RecommendationUri, _ct);

        await GetOkAsync(arranged, "similar/VBIAX");
        await GetOkAsync(arranged, "similar/VOO");
        await GetOkAsync(arranged, "topics/InterestRate");

        var after = await arranged.Client.GetStringAsync(arranged.RecommendationUri, _ct);
        Assert.Equal(before, after);
        var logs = arranged.Factory.Services.GetFakeLogCollector().GetSnapshot();
        Assert.Contains(logs, r => r.Message.Contains("GetSimilarInstrumentsQuery", StringComparison.Ordinal));
        Assert.All(logs, r => Assert.DoesNotContain(RiskSentence, $"{r.Message} {r.Exception}", StringComparison.Ordinal));
        Assert.All(logs, r => Assert.DoesNotContain("synthetic objective", $"{r.Message} {r.Exception}", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Ingestion_OfADifferentDocument_RemovesTheFundUntilItsDocumentMatchesAgainWithoutRestart()
    {
        await using var arranged = await ArrangeAsync();
        var initial = await TickersAsync(arranged, "topics/Credit");
        var fund = initial.First(t => t != "VBIAX")!;

        await UploadAsync(arranged.Factory, fund, Prospectus(fund, objective: "The Fund seeks a revised synthetic objective."), HttpStatusCode.Created);
        var afterChange = await TickersAsync(arranged, "topics/Credit");
        await UploadAsync(arranged.Factory, fund, arranged.Pdfs[fund], HttpStatusCode.OK); // the same bytes: reinstated
        var afterReinstate = await TickersAsync(arranged, "topics/Credit");

        Assert.Contains(fund, initial);
        Assert.DoesNotContain(fund, afterChange);
        Assert.Equal(initial, afterReinstate);
    }

    [Fact]
    public async Task SeedImport_InProcess_InvalidatesTheUsableChunks()
    {
        await using var arranged = await ArrangeAsync();
        var initial = await GetOkAsync(arranged, "topics/Credit");

        // A new seed without any VOO vector (and still none usable for VYM).
        var next = EmbeddingSeeds.Create(new string('c', 64),
            [.. arranged.Chunks.Where(c => c.Id.Ticker.Value is not "VOO" and not "VYM").Select(c => (c.Id.ToString(), c.Fingerprint, arranged.Vectors[c.Id.ToString()]))]);
        await using (var scope = arranged.Factory.Services.CreateAsyncScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<EmbeddingSeedImporter>().ImportAsync(next, _ct);
            Assert.True(result.Value.Imported);
        }

        var body = await GetOkAsync(arranged, "topics/Credit");
        Assert.Equal(arranged.ExpectedExcluded(null), initial.GetProperty("excludedWithoutCurrentEmbeddings").GetInt32());
        Assert.DoesNotContain(Items(body), i => i.GetProperty("ticker").GetString() == "VOO");
        Assert.Equal(arranged.ExpectedExcluded(null) + 1, body.GetProperty("excludedWithoutCurrentEmbeddings").GetInt32());
    }

    /// <summary>
    /// Ingests <see cref="Documented"/>, rebuilds their chunks, then starts the Api with a seed of those chunks (VYM's under
    /// another hash prefix: stale), signs in, and creates the Balanced recommendation.
    /// </summary>
    private async Task<Arranged> ArrangeAsync(Func<Chunk, float[]?>? vector = null, bool logs = false)
    {
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        IReadOnlyList<Chunk> chunks;
        var pdfs = Documented.ToDictionary(t => t, t => Prospectus(t));
        await using (var ingest = EntraTokens.CreateFactory(connection, EmbeddingSeeds.Ship(null)))
        {
            foreach (var ticker in Documented)
            {
                await UploadAsync(ingest, ticker, pdfs[ticker], HttpStatusCode.Created);
            }

            await using var scope = ingest.Services.CreateAsyncScope();
            var documents = await scope.ServiceProvider.GetRequiredService<IProspectusReadService>()
                .GetCurrentSectionsAsync(ChunkingPolicies.Current.Sections, _ct);
            chunks = [.. documents.SelectMany(d => Chunker.Chunk(ChunkingPolicies.Current, d.Ticker, d.Hash, d.Sections))];
        }

        var random = new Random(18);
        var vectors = chunks.ToDictionary(c => c.Id.ToString(), c => vector?.Invoke(c) ?? Random(random), StringComparer.Ordinal);
        var topics = RiskTopics.V1.Topics.Select(_ => Random(random)).ToArray();
        var seed = EmbeddingSeeds.Create(new string('a', 64),
            [.. chunks.Select(c => (c.Id.Ticker.Value == "VYM" ? c.Id.ToString().Replace(c.Id.HashPrefix, StalePrefix, StringComparison.Ordinal) : c.Id.ToString(),
                c.Fingerprint, vectors[c.Id.ToString()]))],
            i => topics[i]);
        var factory = EntraTokens.CreateFactory(connection, builder =>
        {
            EmbeddingSeeds.Ship(seed)(builder);
            if (logs)
            {
                builder.UseSetting("Logging:LogLevel:Default", "Trace");
                builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Trace");
                builder.ConfigureTestServices(services => services.AddLogging(logging => logging.AddFakeLogging()));
            }
        });
        var client = await SignedInAsync(factory, _ct);
        var assessmentId = (await SubmitCreatedAsync(client, Balanced, _ct)).GetProperty("id").GetGuid();
        using var created = await client.PostAsync(new Uri($"/api/v1/assessments/{assessmentId}/recommendation", UriKind.Relative), null, _ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var recommendation = await created.Content.ReadFromJsonAsync<JsonElement>(_ct);
        Assert.Equal("VBIAX", recommendation.GetProperty("primary").GetProperty("instrument").GetProperty("ticker").GetString());
        Assert.False(recommendation.GetProperty("outcomes").EnumerateArray().Single(o => o.GetProperty("ticker").GetString() == "VGT")
            .GetProperty("eligible").GetBoolean());
        return new Arranged(factory, client, assessmentId, recommendation, pdfs, chunks, vectors, topics);
    }

    /// <summary>Values in the first 16 dimensions only: distinct distances, far from ties.</summary>
    private static float[] Random(Random random)
    {
        var vector = new float[EmbeddingModelInfo.StoredDimension];
        for (var i = 0; i < 16; i++)
        {
            vector[i] = (float)((random.NextDouble() * 2) - 1);
        }

        return vector;
    }

    /// <summary>Invented text only (ADR-0007): an objective and a Principal Risks section of two chunks.</summary>
    private static byte[] Prospectus(string ticker, string? objective = null) => SyntheticProspectusPdf.Build(
    [
        $"Example {ticker} Fund", "Summary Prospectus",
        "Investment Objective", objective ?? $"The Fund seeks a synthetic objective for {ticker}.",
        "Fees and Expenses", "This table describes the fees you may pay.",
        "Principal Risks",
        .. Enumerable.Range(1, 24).Select(n => $"{RiskSentence} {n} of {ticker} describes how the Fund could lose money."),
        "Tax Information", "Distributions may be taxable.",
    ]);

    private async Task UploadAsync(VestAlignApiFactory factory, string ticker, byte[] pdf, HttpStatusCode expected)
    {
        using var admin = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(DevIdentities.Admin.ObjectId, role: AuthorizationPolicies.CatalogAdminRole));
        var file = new ByteArrayContent(pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        using var form = new MultipartFormDataContent { { file, "file", "prospectus.pdf" } };
        using var response = await admin.PostAsync(new Uri($"/api/v1/admin/instruments/{ticker}/prospectus", UriKind.Relative), form, _ct);
        Assert.Equal(expected, response.StatusCode);
    }

    private async Task DeactivateAsync(Arranged arranged, string ticker)
    {
        arranged.Deactivated.Add(ticker);
        using var admin = EntraTokens.CreateClient(arranged.Factory, EntraTokens.CreateToken(DevIdentities.Admin.ObjectId, role: AuthorizationPolicies.CatalogAdminRole));
        using var detail = await admin.GetAsync(new Uri($"/api/v1/instruments/{ticker}", UriKind.Relative), _ct);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"/api/v1/admin/instruments/{ticker}/deactivate", UriKind.Relative));
        request.Headers.TryAddWithoutValidation("If-Match", detail.Headers.ETag!.Tag);
        using var response = await admin.SendAsync(request, _ct);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private async Task<JsonElement> GetOkAsync(Arranged arranged, string path)
    {
        using var response = await arranged.Client.GetAsync(arranged.Uri(path), _ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(_ct);
    }

    private async Task<string?[]> TickersAsync(Arranged arranged, string path) =>
        [.. Items(await GetOkAsync(arranged, path)).Select(i => i.GetProperty("ticker").GetString())];

    private async Task AssertProblemAsync(HttpClient client, Uri uri, string code)
    {
        using var response = await client.GetAsync(uri, _ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>(_ct)).GetProperty("code").GetString());
    }

    private static JsonElement[] Items(JsonElement body) => [.. body.GetProperty("items").EnumerateArray()];

    private sealed record Expected(string Ticker, string ChunkId);

    private sealed record Arranged(
        VestAlignApiFactory Factory, HttpClient Client, Guid AssessmentId, JsonElement Recommendation,
        Dictionary<string, byte[]> Pdfs, IReadOnlyList<Chunk> Chunks,
        Dictionary<string, float[]> Vectors, float[][] Topics) : IAsyncDisposable
    {
        public HashSet<string> Deactivated { get; } = [];

        public Uri RecommendationUri => new($"/api/v1/assessments/{AssessmentId}/recommendation", UriKind.Relative);

        public Uri Uri(string path) => new($"/api/v1/assessments/{AssessmentId}/recommendation/{path}", UriKind.Relative);

        public string ExcerptOf(string chunkId) =>
            ExcerptBuilder.Build(Chunks.Single(c => c.Id.ToString() == chunkId).Text, 500, 200).Text;

        public string SectionOf(string chunkId) => Chunks.Single(c => c.Id.ToString() == chunkId).Id.Section.ToString();

        /// <summary>Eligible in the snapshot and not deactivated since, the source left out.</summary>
        public HashSet<string> Candidates(string? source) =>
            [.. Recommendation.GetProperty("outcomes").EnumerateArray()
                .Where(o => o.GetProperty("eligible").GetBoolean())
                .Select(o => o.GetProperty("ticker").GetString()!)
                .Where(t => t != source && !Deactivated.Contains(t))];

        /// <summary>Usable: every chunk but VYM's (stored under another hash prefix).</summary>
        public ILookup<string, Chunk> Usable(string? source) =>
            Chunks.Where(c => c.Id.Ticker.Value != "VYM" && Candidates(source).Contains(c.Id.Ticker.Value)).ToLookup(c => c.Id.Ticker.Value);

        public int ExpectedExcluded(string? source) => Candidates(source).Count(t => !Usable(source).Contains(t));

        public List<Expected> BruteForceSimilar(string source)
        {
            var centroid = Centroid(Chunks.Where(c => c.Id.Ticker.Value == source));
            return [.. Usable(source)
                .Select(g => (Ticker: g.Key, Distance: Cosine(Centroid(g), centroid),
                    Best: g.OrderBy(c => Cosine(Vectors[c.Id.ToString()], centroid)).ThenBy(c => c.Id.ToString(), StringComparer.Ordinal).First()))
                .OrderBy(x => x.Distance).ThenBy(x => x.Ticker, StringComparer.Ordinal)
                .Take(3)
                .Select(x => new Expected(x.Ticker, x.Best.Id.ToString()))];
        }

        public List<Expected> BruteForceTopic(int topicIndex)
        {
            var topic = Topics[topicIndex].Select(v => (double)v).ToArray();
            return [.. Usable(null)
                .Select(g => g.Select(c => (Chunk: c, Distance: Cosine(Vectors[c.Id.ToString()], topic)))
                    .OrderBy(x => x.Distance).ThenBy(x => x.Chunk.Id.ToString(), StringComparer.Ordinal).First())
                .OrderBy(x => x.Distance).ThenBy(x => x.Chunk.Id.Ticker.Value, StringComparer.Ordinal)
                .Take(5)
                .Select(x => new Expected(x.Chunk.Id.Ticker.Value, x.Chunk.Id.ToString()))];
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await Factory.DisposeAsync();
        }

        private double[] Centroid(IEnumerable<Chunk> chunks)
        {
            var list = chunks.Select(c => Vectors[c.Id.ToString()]).ToList();
            return [.. Enumerable.Range(0, EmbeddingModelInfo.StoredDimension).Select(d => list.Average(v => (double)v[d]))];
        }

        private static double Cosine(float[] a, double[] b) => Cosine(a.Select(v => (double)v).ToArray(), b);

        private static double Cosine(double[] a, double[] b)
        {
            double dot = 0, na = 0, nb = 0;
            for (var i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                na += a[i] * a[i];
                nb += b[i] * b[i];
            }

            return 1 - (dot / (Math.Sqrt(na) * Math.Sqrt(nb)));
        }
    }
}
