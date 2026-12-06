using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Docker;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace VestAlign.AppHost.Tests;

// ADR-0008: Deploy:Target selects local (default) or compose; the compose model has api and web, no database service
// and no dashboard. Built in publish mode, never started, nothing published. Placeholder Entra values only.
public sealed class DeployTargetTests
{
    [Fact]
    public async Task Compose_Model_HasApiAndWebWithoutPostgresOrDashboard()
    {
        var model = await ModelAsync("--Deploy:Target", " Compose ");

        Assert.Contains(model.Resources, r => r.Name == "api");
        Assert.IsType<ContainerResource>(Assert.Single(model.Resources, r => r.Name == "web"), exactMatch: false);
        Assert.DoesNotContain(model.Resources, r => r is PostgresServerResource or PostgresDatabaseResource);
        Assert.False(Assert.Single(model.Resources.OfType<DockerComposeEnvironmentResource>()).DashboardEnabled);
        Assert.DoesNotContain(model.Resources, r => r.Name.EndsWith("-dashboard", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("local")]
    [InlineData("")]
    public async Task Local_Model_IsTheRunModel(string target)
    {
        // One argument, so an empty value reaches configuration (the testing builder refuses an empty array item).
        var model = await ModelAsync($"--Deploy:Target={target}");

        Assert.Contains(model.Resources, r => r is PostgresServerResource);
        Assert.Empty(model.Resources.OfType<DockerComposeEnvironmentResource>());
        // The Angular dev server on its fixed port, not the entry container.
        var web = Assert.Single(model.Resources, r => r.Name == "web");
        Assert.Contains(web.Annotations.OfType<EndpointAnnotation>(), e => e.Port == 4200);
    }

    [Fact]
    public async Task InvalidTarget_FailsTheAppHost()
    {
        var exception = await Assert.ThrowsAnyAsync<Exception>(() => ModelAsync("--Deploy:Target", "azure"));

        Assert.Contains("Deploy:Target must be 'local' or 'compose'", exception.ToString(), StringComparison.Ordinal);
    }

    // The committed output of scripts/compose-publish.ps1 (contract rows 2, 3 and 6).
    [Fact]
    public void ComposeFile_MapsTheDatabaseVariableAndPublishesNoPort()
    {
        var yaml = File.ReadAllText(Path.Combine(RepositoryRoot(), "deploy", "compose", "docker-compose.yaml"));

        Assert.Contains("ConnectionStrings__vestalign: \"${VESTALIGN_DB_CONNECTION_STRING}\"", yaml, StringComparison.Ordinal);
        Assert.DoesNotContain("ports:", yaml, StringComparison.Ordinal);
        Assert.DoesNotContain("postgres", yaml, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<DistributedApplicationModel> ModelAsync(params string[] settings)
    {
        var ct = TestContext.Current.CancellationToken;
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.VestAlign_AppHost>(
            ["--operation", "publish", .. settings], ct);
        var app = await builder.BuildAsync(ct);
        var model = app.Services.GetRequiredService<DistributedApplicationModel>();
        await app.DisposeAsync();
        return model;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "VestAlign.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("VestAlign.slnx not found above the test output.");
    }
}
