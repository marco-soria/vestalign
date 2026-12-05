using VestAlign.Api;
using VestAlign.Api.ApiDocs;
using VestAlign.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();
builder.AddVestAlignApiDocs();

var app = builder.Build();

app.MapDefaultEndpoints();
app.MapVestAlignApiDocs();
app.V1();

app.Run();
