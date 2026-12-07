using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace VestAlign.Api.IntegrationTests;

public sealed class ProblemDetailsTests(PostgresFixture postgres)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("NotFound", HttpStatusCode.NotFound)]
    [InlineData("Conflict", HttpStatusCode.Conflict)]
    [InlineData("Unauthorized", HttpStatusCode.Unauthorized)]
    [InlineData("Forbidden", HttpStatusCode.Forbidden)]
    [InlineData("PreconditionFailed", HttpStatusCode.PreconditionFailed)]
    [InlineData("PreconditionRequired", (HttpStatusCode)428)]
    [InlineData("Unprocessable", HttpStatusCode.UnprocessableEntity)]
    [InlineData("ContentTooLarge", HttpStatusCode.RequestEntityTooLarge)]
    public async Task ToHttpResult_ErrorType_MapsToStatusWithCodeAndTraceId(string type, HttpStatusCode expected)
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: ErrorProbe.Map);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(ErrorProbe.ErrorsPath + type, UriKind.Relative), _ct);

        Assert.Equal(expected, response.StatusCode);
        var problem = await ProblemAsync(response);
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        Assert.Equal($"Probe.{type}", problem.GetProperty("code").GetString());
        Assert.Equal("Fixed probe text.", problem.GetProperty("detail").GetString());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task ToHttpResult_Validation_Returns400WithFieldCodes()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: ErrorProbe.Map);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(ErrorProbe.ErrorsPath + "Validation", UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ProblemAsync(response);
        Assert.Equal("Validation.Failed", problem.GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
        var errors = problem.GetProperty("errors");
        Assert.Equal(["Name.Required", "Name.TooShort"], errors.GetProperty("name").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal(["Age.OutOfRange"], errors.GetProperty("age").EnumerateArray().Select(e => e.GetString()));
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task UnhandledException_AnyEnvironment_Returns500WithoutExceptionText(string environment)
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString, configure: builder =>
        {
            ErrorProbe.Map(builder);
            EntraTokens.UseEnvironment(builder, environment);
        });
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(ErrorProbe.ThrowPath, UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(_ct);
        Assert.DoesNotContain("secret", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(nameof(InvalidOperationException), body, StringComparison.Ordinal);
        Assert.DoesNotContain("   at ", body, StringComparison.Ordinal);
        var problem = JsonSerializer.Deserialize<JsonElement>(body);
        Assert.Equal("An unexpected error occurred.", problem.GetProperty("title").GetString());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task UnknownRoute_Returns404ProblemDetails()
    {
        await using var factory = new VestAlignApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/does-not-exist", UriKind.Relative), _ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ProblemAsync(response);
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
    }

    private async Task<JsonElement> ProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return await response.Content.ReadFromJsonAsync<JsonElement>(_ct);
    }
}
