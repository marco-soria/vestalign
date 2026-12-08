using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;

namespace VestAlign.Api.IntegrationTests;

// Contract row 8: JSON lines on stdout everywhere except Development. No database: the host is never started.
public sealed class ConsoleLoggingTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void ConfigureConsoleLogging_OutsideDevelopment_SelectsSingleLineUtcJson(string environment)
    {
        using var host = Build(environment);

        Assert.Equal(ConsoleFormatterNames.Json, host.Services.GetRequiredService<IOptions<ConsoleLoggerOptions>>().Value.FormatterName);
        var json = host.Services.GetRequiredService<IOptions<JsonConsoleFormatterOptions>>().Value;
        Assert.True(json.IncludeScopes);
        Assert.True(json.UseUtcTimestamp);
        Assert.Equal("yyyy-MM-ddTHH:mm:ss.fffZ", json.TimestampFormat);
        Assert.False(json.JsonWriterOptions.Indented);
    }

    [Fact]
    public void ConfigureConsoleLogging_Development_KeepsTheSimpleConsole()
    {
        using var host = Build(Environments.Development);

        Assert.NotEqual(ConsoleFormatterNames.Json, host.Services.GetRequiredService<IOptions<ConsoleLoggerOptions>>().Value.FormatterName);
    }

    private static IHost Build(string environment)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = environment });
        builder.ConfigureConsoleLogging();
        return builder.Build();
    }
}
