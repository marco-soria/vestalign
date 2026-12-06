using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace VestAlign.AppHost.Tests;

// ADR-0006: Entra settings reach the Api only when Entra:TenantId is set. dev-session.ps1 -DevAuth blanks it with a
// space, which must count as unset so the Api runs its development token issuer. Placeholder values only.
public sealed class EntraModelTests
{
    // The parameters the Api's Authority and Audience variables are built from.
    private static readonly string[] EntraParameters = ["entra-tenant-id", "entra-tenant-subdomain", "entra-api-client-id"];

    [Fact]
    public async Task Api_EntraTenantSet_HasEntraParameters()
    {
        var resources = await ResourceNamesAsync(
            "--Entra:TenantId", "00000000-0000-4000-8000-0000000000e1",
            "--Entra:TenantSubdomain", "example",
            "--Entra:ApiClientId", "00000000-0000-4000-8000-0000000000a1");

        Assert.All(EntraParameters, name => Assert.Contains(name, resources));
    }

    [Fact]
    public async Task Api_EntraTenantWhitespace_HasNoEntraParameters()
    {
        var resources = await ResourceNamesAsync("--Entra:TenantId", " ");

        Assert.All(EntraParameters, name => Assert.DoesNotContain(name, resources));
    }

    private static async Task<string[]> ResourceNamesAsync(params string[] settings)
    {
        var ct = TestContext.Current.CancellationToken;
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.VestAlign_AppHost>(
            ["--operation", "publish", .. settings], ct);
        await using var app = await builder.BuildAsync(ct);
        return [.. app.Services.GetRequiredService<DistributedApplicationModel>().Resources.Select(r => r.Name)];
    }
}
