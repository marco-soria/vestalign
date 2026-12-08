using System.Text.Json;
using System.Xml.Linq;

namespace VestAlign.ArchitectureTests;

// ADR-0009 (Brief #17) and ADR-0010 (Brief #20): models run only in the development tools. The deployed Api carries no
// model client, and nothing but the AppHost (by path, with -WithAi) knows the tools.
public sealed class EmbeddingToolRulesTests
{
    private static readonly string[] ModelPackages =
        ["OllamaSharp", "Microsoft.Extensions.AI", "CommunityToolkit.Aspire.", "VestAlign.EmbeddingTool", "VestAlign.ContextCatalogTool"];

    [Fact]
    public void Api_RuntimeDependencies_HaveNoModelClientNorTheTool()
    {
        // The Api's deps.json lists every package and project of its runtime closure.
        var depsFile = Path.Combine(AppContext.BaseDirectory, "VestAlign.Api.deps.json");
        using var deps = JsonDocument.Parse(File.ReadAllText(depsFile));
        var libraries = deps.RootElement.GetProperty("libraries").EnumerateObject().Select(l => l.Name.Split('/')[0]).ToList();

        Assert.Contains("VestAlign.Infrastructure", libraries);
        Assert.DoesNotContain(libraries, name => ModelPackages.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
    }

    [Theory]
    [InlineData("VestAlign.EmbeddingTool")]
    [InlineData("VestAlign.ContextCatalogTool")]
    public void Projects_NoneReferencesTheTool(string tool)
    {
        var root = RepositoryRoot();
        var projects = Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();

        var referencing = projects
            .Where(path => XDocument.Load(path).Descendants("ProjectReference")
                .Any(r => ((string?)r.Attribute("Include") ?? "").Contains(tool, StringComparison.OrdinalIgnoreCase)))
            .Select(path => Path.GetRelativePath(root, path))
            .ToList();

        Assert.Contains(projects, path => path.EndsWith($"{tool}.csproj", StringComparison.Ordinal));
        Assert.Empty(referencing);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && directory.GetFiles("*.slnx").Length == 0)
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("No *.slnx above the test output.");
    }
}
