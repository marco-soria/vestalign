using Testcontainers.PostgreSql;
using VestAlign.Shared;

[assembly: AssemblyFixture(typeof(VestAlign.Api.IntegrationTests.PostgresFixture))]

namespace VestAlign.Api.IntegrationTests;

/// <summary>One PostgreSQL container per test assembly, same image and digest as the AppHost.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder(PostgresImage.Reference).Build();

    public string ConnectionString => _postgres.GetConnectionString();

    public ValueTask InitializeAsync() => new(_postgres.StartAsync());

    public ValueTask DisposeAsync() => _postgres.DisposeAsync();
}
