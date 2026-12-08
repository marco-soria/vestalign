using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace VestAlign.AppHost.Tests;

// Briefs #17 and #20: the local models and the AI tools exist only with VestAlign:Ai:Enabled=true (dev-session.ps1 -WithAi).
public sealed class EmbeddingToolModelTests
{
    private static readonly string[] AiResources = ["ollama", "embeddings", "embedding-tool", "context-model", "context-catalog-tool"];

    [Fact]
    public async Task Model_AiNotEnabled_HasNoModelNorTool()
    {
        await using var app = await BuildAsync();

        var names = Model(app).Resources.Select(r => r.Name).ToList();

        Assert.All(AiResources, name => Assert.DoesNotContain(name, names));
    }

    [Fact]
    public async Task Model_AiEnabled_ToolStartsExplicitlyAndReferencesDatabaseAndPinnedModel()
    {
        await using var app = await BuildAsync("--VestAlign:Ai:Enabled", "true");
        var resources = Model(app).Resources;

        var tool = Assert.Single(resources, r => r.Name == "embedding-tool");
        var model = Assert.Single(resources, r => r.Name == "embeddings");
        var ollama = Assert.Single(resources, r => r.Name == "ollama");

        Assert.Contains(tool.Annotations, a => a is ExplicitStartupAnnotation);
        var waits = tool.Annotations.OfType<WaitAnnotation>().Select(w => w.Resource.Name).ToList();
        Assert.Contains("vestalign", waits);
        Assert.Contains("embeddings", waits);
        Assert.Equal("nomic-embed-text:v1.5", Assert.IsType<OllamaModelResource>(model).ModelName);
        Assert.Same(ollama, Assert.IsType<OllamaModelResource>(model).Parent);
        // The Api never gets the model (ADR-0009).
        var api = Assert.Single(resources, r => r.Name == "api");
        Assert.DoesNotContain(api.Annotations.OfType<WaitAnnotation>(), w => w.Resource.Name is "embeddings" or "ollama");
        Assert.DoesNotContain(api.Annotations.OfType<ResourceRelationshipAnnotation>(), r => r.Resource.Name is "embeddings" or "ollama");
    }

    [Fact]
    public async Task Model_AiEnabled_ContextToolStartsExplicitlyWithThePinnedChatModelAndNoDatabase()
    {
        await using var app = await BuildAsync("--VestAlign:Ai:Enabled", "true");
        var resources = Model(app).Resources;

        var tool = Assert.Single(resources, r => r.Name == "context-catalog-tool");
        var model = Assert.IsType<OllamaModelResource>(Assert.Single(resources, r => r.Name == "context-model"));

        Assert.Contains(tool.Annotations, a => a is ExplicitStartupAnnotation);
        var waits = tool.Annotations.OfType<WaitAnnotation>().Select(w => w.Resource.Name).ToList();
        Assert.Contains("context-model", waits);
        Assert.DoesNotContain("vestalign", waits);
        Assert.Equal("phi4-mini:3.8b", model.ModelName);
        Assert.Same(Assert.Single(resources, r => r.Name == "ollama"), model.Parent);
        var api = Assert.Single(resources, r => r.Name == "api");
        Assert.DoesNotContain(api.Annotations.OfType<WaitAnnotation>(), w => w.Resource.Name == "context-model");
        Assert.DoesNotContain(api.Annotations.OfType<ResourceRelationshipAnnotation>(), r => r.Resource.Name == "context-model");
    }

    private static async Task<DistributedApplication> BuildAsync(params string[] settings)
    {
        var ct = TestContext.Current.CancellationToken;
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.VestAlign_AppHost>(
            ["--operation", "publish", .. settings], ct);
        return await builder.BuildAsync(ct);
    }

    private static DistributedApplicationModel Model(DistributedApplication app) =>
        app.Services.GetRequiredService<DistributedApplicationModel>();
}
