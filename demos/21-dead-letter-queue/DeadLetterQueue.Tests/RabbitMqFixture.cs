// Copied from demos/19-pub-sub.
using DotNet.Testcontainers.Builders;
using RabbitMQ.Client;
using Testcontainers.RabbitMq;
using Xunit;

namespace DeadLetterQueue.Tests;

// One RabbitMQ container shared by the demo's tests (a class fixture); each test opens its own connection
// and declares its own queue in it.
public sealed class RabbitMqFixture : IAsyncLifetime
{
    private RabbitMqContainer? _container;

    public async ValueTask InitializeAsync()
    {
        try
        {
            // The image overload: the parameterless builder is [Obsolete] and fails the build.
            _container = new RabbitMqBuilder("rabbitmq:4.4-alpine").Build();
            await _container.StartAsync();
        }
        catch (DockerUnavailableException noDocker)
        {
            // Fail, never skip: a skipped proof looks green.
            throw new InvalidOperationException("Start Docker Desktop (Linux containers) to run this demo", noDocker);
        }
    }

    public Task<IConnection> CreateConnectionAsync(CancellationToken ct) =>
        new ConnectionFactory { Uri = new Uri(_container!.GetConnectionString()) }.CreateConnectionAsync(ct);

    public ValueTask DisposeAsync() => _container?.DisposeAsync() ?? ValueTask.CompletedTask;
}
