namespace Outbox.Tests;

// The crash: the process dies at the first publish, before the message reaches the broker.
// Later calls go through to the recorder, so a test can show nothing got there.
public sealed class CrashOnFirstCallPublisher(RecordingPublisher broker) : IMessagePublisher
{
    private bool _crashed;

    public Task PublishAsync(string type, string payload, Guid messageId, CancellationToken ct)
    {
        if (!_crashed)
        {
            _crashed = true;
            throw new SimulatedCrashException();
        }

        return broker.PublishAsync(type, payload, messageId, ct);
    }
}

public sealed class SimulatedCrashException() : Exception("Simulated crash before the message reached the broker");
