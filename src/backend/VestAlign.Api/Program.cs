using System.Diagnostics;
using System.Text.Json.Serialization;
using VestAlign.Api;
using VestAlign.Api.ApiDocs;
using VestAlign.Api.Authentication;
using VestAlign.Api.Endpoints;
using VestAlign.Api.Errors;
using VestAlign.Api.RequestProtection;
using VestAlign.Api.Versioning;
using VestAlign.Application;
using VestAlign.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.AddInfrastructure();
builder.AddVestAlignApiDocs();
builder.AddVestAlignForwardedHeaders();
builder.AddVestAlignRateLimiting();
// Request bodies up to 10 MB, the prospectus upload limit (VA-AR-002); larger ones are 413. Kestrel's default is 30 MB.
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = 10 * 1024 * 1024);
builder.AddVestAlignAuthentication();
// Enums travel as their names (profile levels, axes, horizon bands): codes the SPA renders, not numbers.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// RFC 9457 for every error the Api writes: results, exceptions and bare status codes (404, 405).
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseVestAlignForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
// Authentication first, so the rate limiter can charge a signed-in caller to its own partition; authorization after it,
// so a flood of rejected calls is still limited.
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapVestAlignApiDocs();
app.V1().MapMetaEndpoints().MapMethodologyEndpoints().MapMeEndpoints().MapQuestionnaireEndpoints().MapAssessmentEndpoints()
    .MapRecommendationEndpoints().MapExplorationEndpoints().MapCatalogEndpoints().MapProspectusEndpoints()
    .MapVersionEndpoints();
if (app.UsesDevTokenIssuer())
{
    app.MapDevTokenEndpoints();
}

app.Run();

/// <summary>Exposed for <c>WebApplicationFactory&lt;Program&gt;</c> in the integration tests.</summary>
public partial class Program;
