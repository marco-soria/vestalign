using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OllamaSharp;
using VestAlign.Application.Features.Recommendations.Narrative;
using VestAlign.Infrastructure.Narrative;

// Development only (ADR-0010, Brief #20): asks the pinned local chat model for one context paragraph per key, with the
// Api's own prompt and validator, and writes a draft catalog (reviewedOn: null) to
// src/backend/VestAlign.Infrastructure/Narrative/context-catalog.json for the owner to review. Started from the Aspire
// dashboard (dev-session.ps1 -WithAi). Prints keys, attempts and rule codes only: never paragraph text.
const string ModelConnectionName = "context-model";
const string ModelName = "phi4-mini:3.8b";
// The Ollama digest of ModelName (sha256 of its registry manifest, checked on 2026-12-08). MIT, about 2.5 GB.
const string ModelDigest = "78fad5d182a7c33065e153a5f8ba210754207ba9d91973f57dffa7f487363753";

var builder = Host.CreateApplicationBuilder(args);
builder.AddOllamaApiClient(ModelConnectionName).AddChatClient();
var outputPath = builder.Configuration["ContextCatalogTool:OutputPath"]
    ?? throw new InvalidOperationException("ContextCatalogTool:OutputPath is not set (the AppHost sets it).");

using var host = builder.Build();
var ct = CancellationToken.None;

// 1. The pinned model, by digest: the catalog names the model that wrote it.
var local = await host.Services.GetRequiredService<IOllamaApiClient>().ListLocalModelsAsync(ct);
var model = local.SingleOrDefault(m => m.Name == ModelName)
    ?? throw new InvalidOperationException($"{ModelName} is not pulled in the local Ollama.");
var digest = model.Digest.Replace("sha256:", "", StringComparison.Ordinal);
if (digest != ModelDigest)
{
    throw new InvalidOperationException($"{ModelName} has digest {digest}; the pinned digest is {ModelDigest}.");
}

// 2. One paragraph per key, up to three attempts until the validator accepts it.
var chat = host.Services.GetRequiredService<IChatClient>();
var validator = EmbeddedContextCatalog.CreateValidator();
List<ContextCatalogEntry> entries = [];
var failed = 0;
Console.WriteLine($"Model {ModelName} ({digest[..12]}), prompt v{ContextPrompt.Version}");
foreach (var key in ContextKeys.All)
{
    List<string> rejections = [];
    string? accepted = null;
    IReadOnlyList<string> broken = [];
    for (var attempt = 1; attempt <= ContextPrompt.Temperatures.Count && accepted is null; attempt++)
    {
        // A retry differs: a higher temperature and fixed notes naming the rules the last answer broke (codes, no text).
        var input = attempt == 1 ? ContextPrompt.Input(key) : ContextPrompt.Retry(key, broken);
        var options = new ChatOptions { Temperature = ContextPrompt.Temperatures[attempt - 1] };
        var response = await chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, ContextPrompt.Instructions), new ChatMessage(ChatRole.User, input)],
            options, ct);
        // Small models sometimes wrap the answer in quotes; the paragraph is what is inside.
        var text = response.Text.Trim().Trim('"').Trim();
        broken = validator.Validate(text);
        if (broken.Count == 0)
        {
            accepted = text;
        }
        else
        {
            rejections.Add($"#{attempt}: {string.Join(' ', broken)}");
        }
    }

    var assetClass = key.AssetClass?.ToString() ?? ContextCatalogFile.NoAssetClass;
    if (accepted is null)
    {
        failed++;
    }
    else
    {
        entries.Add(new ContextCatalogEntry(key.Profile.ToString(), assetClass, accepted));
    }

    var outcome = accepted is null ? "FAILED" : $"ok after {rejections.Count + 1}";
    Console.WriteLine($"{key.Profile,-16} {assetClass,-11} {outcome}{(rejections.Count > 0 ? $"  rejected {string.Join("; ", rejections)}" : "")}");
}

// 3. The draft: the next version, never reviewed here (the owner sets reviewedOn after the review).
var previous = File.Exists(outputPath)
    ? JsonSerializer.Deserialize<ContextCatalogFile>(await File.ReadAllBytesAsync(outputPath, ct), ContextCatalogFile.Options)?.Version ?? 0
    : 0;
var today = DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime);
var catalog = new ContextCatalogFile(previous + 1, ContextPrompt.Version, ModelName, ModelDigest, today, null, entries);
// LF on every machine (.gitattributes eol=lf), so the committed file and the written one are identical.
var json = JsonSerializer.SerializeToUtf8Bytes(catalog, new JsonSerializerOptions(ContextCatalogFile.Options) { WriteIndented = true, NewLine = "\n" });
await File.WriteAllBytesAsync(outputPath, json, ct);
Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"Draft version {catalog.Version}: {entries.Count} of {ContextKeys.All.Count} keys, {failed} failed, file {outputPath}"));
return failed == 0 ? 0 : 1;
