namespace Idempotency.Tests;

// Stands in for the payment provider and counts the charges: each one is money taken from the customer.
public sealed class CountingPaymentGateway : IPaymentGateway
{
    private int _charges;

    public int Charges => _charges;

    public Task ChargeAsync(string orderId, decimal amount, string currency, CancellationToken cancellationToken)
    {
        // Interlocked, because two requests can charge at the same time.
        Interlocked.Increment(ref _charges);
        return Task.CompletedTask;
    }
}
