using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using VestAlign.Api.Authentication;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Embeddings;
using VestAlign.Domain.Prospectuses;
using VestAlign.Tests.Shared;

namespace VestAlign.Api.IntegrationTests;

// Brief #17 (ADR-0009): the migration creates the vector extension and tables; the shipped seed is imported at startup,
// inside the advisory lock, once per seed file hash. Each test gets its own database.
public sealed class EmbeddingImportTests(PostgresFixture postgres)
{
    private const string Chunks = "SELECT count(*) FROM vestalign.prospectus_chunk_embeddings";
    private const string Topics = "SELECT count(*) FROM vestalign.risk_topic_embeddings";
    private const string Imports = "SELECT count(*) FROM vestalign.embedding_seed_imports";
    private const string Prefix = "0123456789ab";
    private static readonly string HashA = new('a', 64);
    private static readonly string HashB = new('b', 64);

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Startup_EmptyDatabase_CreatesExtensionAndImportsSeedOnce()
    {
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        var seed = EmbeddingSeeds.Create(HashA,
            ($"VTI:{Prefix}:PrincipalRisks:0", EmbeddingSeeds.Axis(0)), ($"BND:{Prefix}:PrincipalRisks:0", EmbeddingSeeds.Axis(2)));

        await using (var first = new VestAlignApiFactory(connection, configure: EmbeddingSeeds.Ship(seed)))
        {
            _ = first.Server;
        }

        await using var second = new VestAlignApiFactory(connection, configure: EmbeddingSeeds.Ship(seed));
        _ = second.Server;

        Assert.Equal(1, await ScalarAsync(connection, "SELECT count(*) FROM pg_extension WHERE extname = 'vector'"));
        Assert.Equal((2L, 8L, 1L), (await ScalarAsync(connection, Chunks), await ScalarAsync(connection, Topics), await ScalarAsync(connection, Imports)));
        Assert.Equal(1, await ScalarAsync(connection,
            "SELECT count(*) FROM vestalign.embedding_seed_imports WHERE chunk_count = 2 AND topic_count = 8 " +
            $"AND model = '{EmbeddingSeeds.Model}'"));
    }

    [Fact]
    public async Task Startup_NewSeedHash_ReplacesEveryVector()
    {
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        var old = EmbeddingSeeds.Create(HashA,
            ($"VTI:{Prefix}:PrincipalRisks:0", EmbeddingSeeds.Axis(0)), ($"VTI:{Prefix}:PrincipalRisks:1", EmbeddingSeeds.Axis(2)));
        var next = EmbeddingSeeds.Create(HashB, ($"BND:{Prefix}:InvestmentObjective:0", EmbeddingSeeds.Axis(4)));
        await using (var first = new VestAlignApiFactory(connection, configure: EmbeddingSeeds.Ship(old)))
        {
            _ = first.Server;
        }

        await using var second = new VestAlignApiFactory(connection, configure: EmbeddingSeeds.Ship(next));
        _ = second.Server;

        Assert.Equal((1L, 2L), (await ScalarAsync(connection, Chunks), await ScalarAsync(connection, Imports)));
        Assert.Equal(1, await ScalarAsync(connection,
            "SELECT count(*) FROM vestalign.prospectus_chunk_embeddings WHERE ticker = 'BND' AND section = 'InvestmentObjective' " +
            $"AND chunk_index = 0 AND document_hash_prefix = '{Prefix}'"));
    }

    [Fact]
    public async Task Startup_NoSeedShipped_MigratesWithEmptyTables()
    {
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using var factory = new VestAlignApiFactory(connection, configure: EmbeddingSeeds.Ship(null));

        _ = factory.Server;

        Assert.Equal((0L, 0L), (await ScalarAsync(connection, Chunks), await ScalarAsync(connection, Imports)));
    }

    [Fact]
    public async Task Startup_InvalidSeed_FailsTheStartWithFieldCodes()
    {
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        var seed = EmbeddingSeeds.Create(HashA, ("not-a-chunk-id", EmbeddingSeeds.Axis(0)));
        await using var factory = new VestAlignApiFactory(connection, configure: EmbeddingSeeds.Ship(seed));

        var exception = Assert.ThrowsAny<Exception>(() => factory.Server);

        Assert.Contains("chunks[0].id: Embeddings.ChunkIdInvalid", Messages(exception), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Startup_PlainRoleWithExtensionPrecreated_Migrates()
    {
        var (connection, plainRole) = await PlainRoleDatabaseAsync(createExtension: true);
        await using var factory = new VestAlignApiFactory(plainRole, configure: EmbeddingSeeds.Ship(
            EmbeddingSeeds.Create(HashA, ($"VTI:{Prefix}:PrincipalRisks:0", EmbeddingSeeds.Axis(0)))));

        _ = factory.Server;

        Assert.Equal(1, await ScalarAsync(connection, Chunks));
        Assert.Equal(0, await ScalarAsync(plainRole, "SELECT count(*) FROM pg_roles WHERE rolname = current_user AND rolsuper"));
    }

    [Fact]
    public async Task Startup_PlainRoleWithoutExtension_FailsNamingTheAmendmentRequest()
    {
        var (_, plainRole) = await PlainRoleDatabaseAsync(createExtension: false);
        await using var factory = new VestAlignApiFactory(plainRole, configure: EmbeddingSeeds.Ship(null));

        var exception = Assert.ThrowsAny<Exception>(() => factory.Server);

        Assert.Contains("VA-AR-003", Messages(exception), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CosineQuery_HnswIndex_ReturnsTheNearestChunk()
    {
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        var seed = EmbeddingSeeds.Create(HashA,
            ($"VTI:{Prefix}:PrincipalRisks:0", EmbeddingSeeds.Axis(0)),
            ($"VTI:{Prefix}:PrincipalRisks:1", EmbeddingSeeds.Axis(10)),
            ($"BND:{Prefix}:PrincipalRisks:0", EmbeddingSeeds.Axis(20)));
        await using var factory = new VestAlignApiFactory(connection, configure: EmbeddingSeeds.Ship(seed));
        _ = factory.Server;
        var query = "[" + string.Join(',', EmbeddingSeeds.Axis(10, tilt: 0.2f).Select(v => v.ToString(CultureInfo.InvariantCulture))) + "]";

        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync(_ct);
        // Without a sequential scan the planner must use the HNSW index.
        await using (var off = new NpgsqlCommand("SET enable_seqscan = off", db))
        {
            await off.ExecuteNonQueryAsync(_ct);
        }

        const string Nearest = "SELECT chunk_id FROM vestalign.prospectus_chunk_embeddings ORDER BY embedding <=> @query::vector LIMIT 1";
        await using var command = new NpgsqlCommand(Nearest, db) { Parameters = { new("query", query) } };
        var nearest = (string?)await command.ExecuteScalarAsync(_ct);
        await using var explain = new NpgsqlCommand("EXPLAIN " + Nearest, db) { Parameters = { new("query", query) } };
        var plan = string.Join('\n', await ReadAllAsync(explain));

        Assert.Equal($"VTI:{Prefix}:PrincipalRisks:1", nearest);
        Assert.Contains("ix_prospectus_chunk_embeddings_embedding_cosine", plan, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StalenessQuery_HashPrefixOfAnotherDocument_ReturnsNothingUntilThatDocumentIsCurrent()
    {
        var etfPdf = SyntheticProspectusPdf.Build(SyntheticProspectusPdf.EtfLines);
        var mutualFundPdf = SyntheticProspectusPdf.Build(SyntheticProspectusPdf.MutualFundLines);
        var prefix = DocumentHash.Of(etfPdf).Prefix;
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        var seed = EmbeddingSeeds.Create(HashA,
            ($"VTI:{prefix}:PrincipalRisks:0", EmbeddingSeeds.Axis(0)), ($"VTI:{prefix}:PrincipalRisks:1", EmbeddingSeeds.Axis(2)));
        await using var factory = EntraTokens.CreateFactory(connection, EmbeddingSeeds.Ship(seed));
        using var admin = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(
            DevIdentities.Admin.ObjectId, role: AuthorizationPolicies.CatalogAdminRole));
        // A vector counts only while its hash prefix matches the instrument's current document (ADR-0009).
        const string Usable =
            "SELECT count(*) FROM vestalign.prospectus_chunk_embeddings e " +
            "JOIN vestalign.instruments i ON i.ticker = e.ticker " +
            "JOIN vestalign.prospectus_documents d ON d.instrument_id = i.id AND d.is_current " +
            "AND left(d.sha256, 12) = e.document_hash_prefix WHERE e.ticker = 'VTI'";

        using var other = await UploadAsync(admin, mutualFundPdf);
        var usableWithOtherDocument = await ScalarAsync(connection, Usable);
        using var matching = await UploadAsync(admin, etfPdf);
        var usableWithMatchingDocument = await ScalarAsync(connection, Usable);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (other.StatusCode, matching.StatusCode));
        Assert.Equal((0L, 2L), (usableWithOtherDocument, usableWithMatchingDocument));
    }

    [Fact]
    public async Task UsableChunks_StoredFingerprintOfOtherText_ExcludesOnlyThatChunk()
    {
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        IReadOnlyList<Chunk> rebuilt;
        await using (var ingest = EntraTokens.CreateFactory(connection, EmbeddingSeeds.Ship(null)))
        {
            using var admin = EntraTokens.CreateClient(ingest, EntraTokens.CreateToken(
                DevIdentities.Admin.ObjectId, role: AuthorizationPolicies.CatalogAdminRole));
            (await UploadAsync(admin, SyntheticProspectusPdf.Build(SyntheticProspectusPdf.EtfLines))).Dispose();
            rebuilt = await RebuildAsync(ingest);
        }

        // The seed was computed from the same document, but its first chunk from text the code no longer produces
        // (as after a change of the normalization or the cut rules).
        var seed = EmbeddingSeeds.Create(HashA, [.. rebuilt.Select((c, i) =>
            (c.Id.ToString(), i == 0 ? ChunkFingerprint.Of(c.Text + " (old cut)") : c.Fingerprint, EmbeddingSeeds.Axis(2 * i)))]);
        await using var factory = new VestAlignApiFactory(connection, configure: EmbeddingSeeds.Ship(seed));
        _ = factory.Server;
        var stored = await StoredChunksAsync(connection);

        var usable = UsableChunks.Ids(await RebuildAsync(factory), stored);

        Assert.True(rebuilt.Count >= 2, "The synthetic prospectus must give at least two chunks.");
        Assert.Equal(rebuilt.Count, stored.Count);
        Assert.Equal(rebuilt.Skip(1).Select(c => c.Id.ToString()).Order(StringComparer.Ordinal), usable.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task GetCurrentSectionsAsync_CurrentDocument_ReturnsTickerHashAndOnlyTheAskedSections()
    {
        var etfPdf = SyntheticProspectusPdf.Build(SyntheticProspectusPdf.EtfLines);
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        await using var factory = EntraTokens.CreateFactory(connection, EmbeddingSeeds.Ship(null));
        using var admin = EntraTokens.CreateClient(factory, EntraTokens.CreateToken(
            DevIdentities.Admin.ObjectId, role: AuthorizationPolicies.CatalogAdminRole));
        (await UploadAsync(admin, SyntheticProspectusPdf.Build(SyntheticProspectusPdf.MutualFundLines))).Dispose();
        (await UploadAsync(admin, etfPdf)).Dispose();
        await using var scope = factory.Services.CreateAsyncScope();
        var reads = scope.ServiceProvider.GetRequiredService<IProspectusReadService>();

        var documents = await reads.GetCurrentSectionsAsync([SectionKind.InvestmentObjective, SectionKind.PrincipalRisks], _ct);

        var document = Assert.Single(documents);
        Assert.Equal(("VTI", DocumentHash.Of(etfPdf)), (document.Ticker.Value, document.Hash));
        Assert.Equal([SectionKind.InvestmentObjective, SectionKind.PrincipalRisks], document.Sections.Keys.Order());
        Assert.All(document.Sections.Values, text => Assert.False(string.IsNullOrWhiteSpace(text)));
    }

    /// <summary>The chunks the Api rebuilds now from the current documents with the current policy.</summary>
    private async Task<IReadOnlyList<Chunk>> RebuildAsync(VestAlignApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var documents = await scope.ServiceProvider.GetRequiredService<IProspectusReadService>()
            .GetCurrentSectionsAsync(ChunkingPolicies.Current.Sections, _ct);
        return [.. documents.SelectMany(d => Chunker.Chunk(ChunkingPolicies.Current, d.Ticker, d.Hash, d.Sections))];
    }

    private async Task<List<StoredChunk>> StoredChunksAsync(string connection)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync(_ct);
        await using var command = new NpgsqlCommand("SELECT chunk_id, text_fingerprint FROM vestalign.prospectus_chunk_embeddings", db);
        await using var reader = await command.ExecuteReaderAsync(_ct);
        var rows = new List<StoredChunk>();
        while (await reader.ReadAsync(_ct))
        {
            rows.Add(new StoredChunk(reader.GetString(0), reader.GetString(1)));
        }

        return rows;
    }

    /// <summary>A database owned by a new login role that is not a superuser; the extension optionally created first.</summary>
    private async Task<(string Superuser, string PlainRole)> PlainRoleDatabaseAsync(bool createExtension)
    {
        var connection = await TestDatabase.CreateAsync(postgres.ConnectionString, _ct);
        var role = $"r_{Guid.NewGuid():N}";
        const string Password = "plain-role-test";
        // Test-owned names (GUIDs) and SQL, never input.
        await ExecuteAsync(connection, $"CREATE ROLE \"{role}\" LOGIN PASSWORD '{Password}'");
        await ExecuteAsync(connection, $"ALTER DATABASE \"{new NpgsqlConnectionStringBuilder(connection).Database}\" OWNER TO \"{role}\"");
        if (createExtension)
        {
            await ExecuteAsync(connection, "CREATE EXTENSION vector SCHEMA public");
        }

        var plainRole = new NpgsqlConnectionStringBuilder(connection) { Username = role, Password = Password }.ConnectionString;
        return (connection, plainRole);
    }

    private Task<HttpResponseMessage> UploadAsync(HttpClient client, byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var form = new MultipartFormDataContent { { file, "file", "prospectus.pdf" } };
        return client.PostAsync(new Uri("/api/v1/admin/instruments/VTI/prospectus", UriKind.Relative), form, _ct);
    }

    private Task<long> ScalarAsync(string connection, string sql) => TestDatabase.ScalarAsync(connection, sql, _ct);

    private async Task ExecuteAsync(string connection, string sql)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync(_ct);
        await using var command = new NpgsqlCommand(sql, db);
        await command.ExecuteNonQueryAsync(_ct);
    }

    private async Task<List<string>> ReadAllAsync(NpgsqlCommand command)
    {
        var rows = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(_ct);
        while (await reader.ReadAsync(_ct))
        {
            rows.Add(reader.GetString(0));
        }

        return rows;
    }

    private static string Messages(Exception exception)
    {
        var messages = new List<string>();
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            messages.Add(current.Message);
            if (current is AggregateException aggregate)
            {
                messages.AddRange(aggregate.InnerExceptions.Select(Messages));
            }
        }

        return string.Join(" | ", messages);
    }
}
