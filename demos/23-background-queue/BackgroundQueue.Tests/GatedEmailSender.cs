using System.Collections.Concurrent;
using System.Threading.Channels;

namespace BackgroundQueue.Tests;

// A slow email server under the test's control: every send waits until the test calls Release().
public class GatedEmailSender : IEmailSender
{
    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Channel<Guid> _started = Channel.CreateUnbounded<Guid>();
    private readonly ConcurrentQueue<Guid> _sent = new();

    // The orders whose email went out, in order.
    public Guid[] Sent => [.. _sent];

    public Guid? FailFor { get; set; }

    public async Task SendAsync(Guid orderId, CancellationToken ct)
    {
        _started.Writer.TryWrite(orderId);

        // Honours the token, as a real sender would. Otherwise no test would notice a worker that passes stoppingToken.
        await _gate.Task.WaitAsync(ct);

        if (orderId == FailFor)
            throw new InvalidOperationException("The email server refused the message.");

        _sent.Enqueue(orderId);
    }

    // Finishes when the next send has begun, so a test knows the email is under way and not merely planned.
    public Task<Guid> NextStartedAsync(CancellationToken ct) => _started.Reader.ReadAsync(ct).AsTask();

    public void Release() => _gate.SetResult();
}
