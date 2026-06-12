using Npgsql;
using Testcontainers.PostgreSql;

namespace TaskFlow.Infrastructure.Tests;

/// <summary>
/// Shared PostgreSQL container for all repository integration tests. Starts a single
/// postgres:17-alpine instance per test run and applies the real schema from
/// db/init/01-schema.sql (linked into the test output — the single source of truth).
/// Tests isolate themselves by working with their own freshly created users.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:17-alpine").Build();

    public NpgsqlDataSource DataSource { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        DataSource = NpgsqlDataSource.Create(_container.GetConnectionString());

        var schemaPath = Path.Combine(AppContext.BaseDirectory, "db", "01-schema.sql");
        var schemaSql = await File.ReadAllTextAsync(schemaPath);
        await using var command = DataSource.CreateCommand(schemaSql);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        if (DataSource is not null)
        {
            await DataSource.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
