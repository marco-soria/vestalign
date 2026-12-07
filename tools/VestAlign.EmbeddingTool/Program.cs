using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OllamaSharp;
using VestAlign.Application;
using VestAlign.Application.Features.Catalog;
using VestAlign.Application.Features.Embeddings;
using VestAlign.Application.Features.Embeddings.ImportEmbeddingSeed;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Embeddings;
using VestAlign.EmbeddingTool;
using VestAlign.Infrastructure;
using VestAlign.Infrastructure.Embeddings;

// Development only (ADR-0009, Brief #17): reads the current prospectus sections from the local database, chunks them
// with the current chunking policy, embeds chunks and risk topic queries with the pinned local model and writes the seed
// samples/embeddings/prospectus-embeddings-<date>.json. Started from the Aspire dashboard (dev-session.ps1 -WithAi).
// Prints counts only: no prospectus text.
const string ModelConnectionName = "embeddings";
const long SizeLimitBytes = 3 * 1024 * 1024;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddApplication();
builder.AddInfrastructure();
builder.AddOllamaApiClient(ModelConnectionName).AddEmbeddingGenerator();
var outputDirectory = builder.Configuration["EmbeddingTool:OutputDirectory"]
    ?? throw new InvalidOperationException("EmbeddingTool:OutputDirectory is not set (the AppHost sets it).");

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
var services = scope.ServiceProvider;
var ct = CancellationToken.None;
var time = services.GetRequiredService<TimeProvider>();

// 1. The pinned model, by digest: a seed is only comparable with vectors of the same model.
var local = await services.GetRequiredService<IOllamaApiClient>().ListLocalModelsAsync(ct);
var model = local.SingleOrDefault(m => m.Name == NomicEmbedder.ModelName)
    ?? throw new InvalidOperationException($"{NomicEmbedder.ModelName} is not pulled in the local Ollama.");
var digest = model.Digest.Replace("sha256:", "", StringComparison.Ordinal);
if (digest != NomicEmbedder.ModelDigest)
{
    throw new InvalidOperationException($"{NomicEmbedder.ModelName} has digest {digest}; the pinned digest is {NomicEmbedder.ModelDigest}.");
}

// 2. Chunks of every current document, with the current policy.
var policy = ChunkingPolicies.Current;
var documents = await services.GetRequiredService<IProspectusReadService>().GetCurrentSectionsAsync(policy.Sections, ct);
var instruments = await services.GetRequiredService<IInstrumentRepository>().ListAllAsync(ct);
var snapshot = await services.GetRequiredService<ICatalogSnapshotRepository>().GetLatestAsync(ct)
    ?? throw new InvalidOperationException("The catalog has no snapshot: start the Api once first.");
var chunks = documents.SelectMany(d => Chunker.Chunk(policy, d.Ticker, d.Hash, d.Sections)).ToList();

// 3. Vectors: chunks as documents, topics as queries.
var embedder = new NomicEmbedder(services.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>());
var chunkVectors = await embedder.EmbedDocumentsAsync([.. chunks.Select(c => c.Text)], ct);
var topics = RiskTopics.Current;
var topicVectors = await embedder.EmbedQueriesAsync([.. topics.Topics.Select(t => t.QueryText)], ct);

// 4. The seed, checked with the importer's own rules before it is written.
var now = time.GetUtcNow();
var seed = new EmbeddingSeed(
    new EmbeddingSeedHeader(NomicEmbedder.ModelName, NomicEmbedder.ModelDigest, NomicEmbedder.Dimension, policy.Version,
        topics.Version, now, snapshot.SnapshotDate),
    [.. chunks.Select((c, i) => new SeedChunk(c.Id.ToString(), c.Fingerprint, VectorEncoding.Encode(chunkVectors[i])))],
    [.. topics.Topics.Select((t, i) => new SeedTopic(t.Code, VectorEncoding.Encode(topicVectors[i])))]);
var check = EmbeddingSeedImporter.Parse(seed);
if (check.IsFailure)
{
    throw new InvalidOperationException($"The generated seed is invalid: {check.Error.Code}");
}

// LF on every machine (.gitattributes eol=lf), so the reported sha256 is the hash of the committed file.
var path = Path.Combine(outputDirectory, $"prospectus-embeddings-{now.UtcDateTime:yyyy-MM-dd}.json");
Directory.CreateDirectory(outputDirectory);
var json = JsonSerializer.SerializeToUtf8Bytes(seed, new JsonSerializerOptions(EmbeddingSeedReader.Options) { WriteIndented = true, NewLine = "\n" });
await File.WriteAllBytesAsync(path, json, ct);

// 5. Report: counts per ticker, missing sections, tickers without a document, size.
var byTicker = chunks.GroupBy(c => c.Id.Ticker.Value).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Model {NomicEmbedder.ModelName} ({digest[..12]}), chunking policy v{policy.Version}, risk topics v{topics.Version}"));
Console.WriteLine("Ticker  Chunks  Missing sections");
foreach (var document in documents)
{
    var missing = policy.Sections.Where(k => !document.Sections.ContainsKey(k)).Select(k => k.ToString());
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"{document.Ticker.Value,-6}  {byTicker.GetValueOrDefault(document.Ticker.Value),6}  {string.Join(", ", missing)}"));
}

var withoutDocument = instruments.Where(i => i.IsActive).Select(i => i.Ticker.Value)
    .Except(documents.Select(d => d.Ticker.Value), StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Active instruments without a current document: {(withoutDocument.Count == 0 ? "none" : string.Join(", ", withoutDocument))}"));
Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"Documents {documents.Count}, chunks {chunks.Count}, topics {topics.Topics.Count}, file {path}, {json.Length:N0} bytes, sha256 {Convert.ToHexStringLower(SHA256.HashData(json))[..12]}"));
if (json.Length > SizeLimitBytes)
{
    // Brief #17: over 3 MB the seed is not committed; the owner decides (VA-R-007).
    Console.WriteLine("The seed is over the 3 MB limit: do not commit it.");
    return 1;
}

return 0;
