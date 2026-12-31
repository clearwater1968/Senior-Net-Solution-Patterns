using System.Threading.Channels;

namespace BackgroundQueue;

// The orders whose confirmation email is still to be sent. In memory only: a crash loses them.
public class EmailQueue(int capacity)
{
    // PATTERN: the bound. When emails come in faster than they go out, the caller waits instead of memory filling up.
    private readonly Channel<Guid> _channel = Channel.CreateBounded<Guid>(capacity);

    public ValueTask EnqueueAsync(Guid orderId, CancellationToken ct) => _channel.Writer.WriteAsync(orderId, ct);

    // Ends once the queue is completed and empty, not before.
    public IAsyncEnumerable<Guid> ReadAllAsync() => _channel.Reader.ReadAllAsync();

    // No new emails from here on; the ones already queued can still be read. TryComplete, because a host can be
    // stopped twice, and Writer.Complete() throws the second time.
    public void Complete() => _channel.Writer.TryComplete();
}
