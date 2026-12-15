namespace Idempotency;

// Stands in for a real payment provider's adapter (pattern #5), so the app runs on its own.
// The tests replace it with fakes that count or hold the charges.
public sealed class StandInPaymentGateway : IPaymentGateway
{
    public Task ChargeAsync(string orderId, decimal amount, string currency, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
