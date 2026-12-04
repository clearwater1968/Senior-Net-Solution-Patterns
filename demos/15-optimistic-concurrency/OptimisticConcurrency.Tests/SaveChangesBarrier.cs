using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OptimisticConcurrency.Tests;

// Holds each request at SaveChanges until both requests have got there, so both have read the item
// before either writes. Without it the race is real but rare (about 1 run in 50 oversold).
public sealed class SaveChangesBarrier : SaveChangesInterceptor
{
    private int _arrived;
    private readonly TaskCompletionSource _bothArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Increment(ref _arrived) == 2)
            _bothArrived.SetResult();

        // A broken test fails with a TimeoutException after 10 s instead of hanging.
        await _bothArrived.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        return result;
    }
}
