using System.Collections.Concurrent;

namespace DeadLetterQueue.Tests;

// Records every attempt, and fails for the orders it is told to fail for.
// The consumer calls it on its own thread while the test reads the results, hence the lock.
public class FakeOrderPlacedHandler : IOrderPlacedHandler
{
    public const int Always = int.MaxValue;

    private readonly Lock _lock = new();
    private readonly List<Guid> _attempts = [];
    private readonly Dictionary<Guid, int> _failuresLeft = [];
    private readonly ConcurrentDictionary<Guid, TaskCompletionSource> _handled = [];
    private readonly TaskCompletionSource<Guid[]> _firstAttempts = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _firstAttemptsCount;

    // The order ID of each attempt so far, failed ones included.
    public Guid[] Attempts
    {
        get { lock (_lock) return [.. _attempts]; }
    }

    public void FailFor(Guid orderId, int times)
    {
        lock (_lock) _failuresLeft[orderId] = times;
    }

    // Completes at attempt number `count`, with the attempts up to and including that one. Call it before the consumer starts.
    public Task<Guid[]> FirstAttemptsAsync(int count)
    {
        lock (_lock) _firstAttemptsCount = count;
        return _firstAttempts.Task;
    }

    // Completes when the order has been handled without an exception.
    public Task HandledAsync(Guid orderId) => Handled(orderId).Task;

    public Task HandleAsync(OrderPlaced message, CancellationToken ct)
    {
        lock (_lock)
        {
            _attempts.Add(message.OrderId);
            if (_attempts.Count == _firstAttemptsCount)
                _firstAttempts.TrySetResult([.. _attempts]);

            if (_failuresLeft.GetValueOrDefault(message.OrderId) > 0)
            {
                _failuresLeft[message.OrderId]--;
                throw new InvalidOperationException($"Order {message.OrderId} can't be handled.");
            }
        }

        Handled(message.OrderId).TrySetResult();
        return Task.CompletedTask;
    }

    private TaskCompletionSource Handled(Guid orderId) =>
        _handled.GetOrAdd(orderId, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
}
