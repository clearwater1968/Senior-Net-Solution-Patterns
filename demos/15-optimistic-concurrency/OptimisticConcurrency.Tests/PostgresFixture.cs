// Copied from demos/13-repository-vs-dbcontext.
using DotNet.Testcontainers.Builders;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace OptimisticConcurrency.Tests;

// One Postgres container shared by the demo's tests (a class fixture); each test gets its own database in it.
public sealed class PostgresFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;

    public async ValueTask InitializeAsync()
    {
        try
        {
            // The image overload: the parameterless builder is [Obsolete] and fails the build.
            _container = new PostgreSqlBuilder("postgres:18-alpine").Build();
            await _container.StartAsync();
        }
        catch (DockerUnavailableException noDocker)
        {
            // Fail, never skip: a skipped proof looks green.
            throw new InvalidOperationException("Start Docker Desktop (Linux containers) to run this demo", noDocker);
        }
    }

    // A unique database name per test keeps tests apart; the test's EnsureCreated creates it.
    public string NewDatabaseConnectionString() =>
        new NpgsqlConnectionStringBuilder(_container!.GetConnectionString()) { Database = $"test_{Guid.NewGuid():N}" }.ConnectionString;

    public ValueTask DisposeAsync() => _container?.DisposeAsync() ?? ValueTask.CompletedTask;
}
