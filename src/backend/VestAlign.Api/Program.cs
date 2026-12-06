using System.Diagnostics;
using VestAlign.Api;
using VestAlign.Api.ApiDocs;
using VestAlign.Api.Endpoints;
using VestAlign.Api.Errors;
using VestAlign.Api.RequestProtection;
using VestAlign.Application;
using VestAlign.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.AddInfrastructure();
builder.AddVestAlignApiDocs();
builder.AddVestAlignForwardedHeaders();
builder.AddVestAlignRateLimiting();

// RFC 9457 for every error the Api writes: results, exceptions and bare status codes (404, 405).
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseVestAlignForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();

app.MapDefaultEndpoints();
app.MapVestAlignApiDocs();
app.V1().MapMetaEndpoints();

app.Run();

/// <summary>Exposed for <c>WebApplicationFactory&lt;Program&gt;</c> in the integration tests.</summary>
public partial class Program;
