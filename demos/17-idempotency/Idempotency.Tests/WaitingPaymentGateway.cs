namespace Idempotency.Tests;

// Holds a charge open until the test releases it, so a second request can arrive while the first is
// still charging. Deterministic: no timing, no Task.Delay.
public sealed class WaitingPaymentGateway : IPaymentGateway
{
    private readonly TaskCompletionSource _chargeStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _charges;

    public Task ChargeStarted => _chargeStarted.Task;

    public int Charges => _charges;

    public void ReleaseCharge() => _release.SetResult();

    public async Task ChargeAsync(string orderId, decimal amount, string currency, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _charges);
        _chargeStarted.TrySetResult();

        // A broken test fails with a TimeoutException after 10 s instead of hanging.
        await _release.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
    }
}
