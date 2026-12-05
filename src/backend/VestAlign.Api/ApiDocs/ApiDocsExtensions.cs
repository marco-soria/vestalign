using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace VestAlign.Api.ApiDocs;

/// <summary>OpenAPI document <c>v1</c> rendered with Scalar. Mapped only when <c>Api:Docs:Enabled</c> is true.</summary>
internal static class ApiDocsExtensions
{
    public const string DocumentName = "v1";
    public const string EnabledKey = "Api:Docs:Enabled";
    private const string Title = "VestAlign API";

    public static IHostApplicationBuilder AddVestAlignApiDocs(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOpenApi(DocumentName, options => options.AddDocumentTransformer(DescribeDocument));
        return builder;
    }

    public static WebApplication MapVestAlignApiDocs(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>(EnabledKey))
        {
            return app;
        }

        app.MapOpenApi().AllowAnonymous();
        // Scalar 3.x turns on telemetry, its AI agent, MCP and web fonts by default; the docs make no third-party calls.
        app.MapScalarApiReference(options => options
                .WithTitle(Title)
                .DisableTelemetry()
                .DisableAgent()
                .DisableMcp()
                .DisableDefaultFonts()
                .HideDeveloperTools())
            .AllowAnonymous();
        return app;
    }

    private static Task DescribeDocument(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        document.Info = new OpenApiInfo
        {
            Title = Title,
            Version = DocumentName,
            Description = "Educational investment suitability engine. Not a regulated service.",
        };
        // The docs are served from the API itself, so no server list is needed.
        document.Servers = [];
        return Task.CompletedTask;
    }
}
