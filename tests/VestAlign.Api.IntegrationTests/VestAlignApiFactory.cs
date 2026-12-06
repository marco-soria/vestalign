using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace VestAlign.Api.IntegrationTests;

/// <summary>The Api as tests boot it, against the given database and with the API docs switched on or off.</summary>
public sealed class VestAlignApiFactory(string connectionString, bool docsEnabled = false) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:vestalign", connectionString);
        // Explicit, because appsettings.Development.json switches the docs on.
        builder.UseSetting("Api:Docs:Enabled", docsEnabled ? "true" : "false");
    }
}
