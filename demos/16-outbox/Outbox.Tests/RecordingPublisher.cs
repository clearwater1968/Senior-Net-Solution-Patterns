namespace Outbox.Tests;

// The broker after a restart: it works, and remembers every message it was given.
public sealed class RecordingPublisher : IMessagePublisher
{
    public List<(string Type, string Payload, Guid MessageId)> Published { get; } = [];

    public Task PublishAsync(string type, string payload, Guid messageId, CancellationToken ct)
    {
        Published.Add((type, payload, messageId));
        return Task.CompletedTask;
    }
}
