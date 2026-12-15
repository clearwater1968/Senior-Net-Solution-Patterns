// Copied from demos/05-adapter.
namespace Idempotency;

// Charging a customer, shaped by what checkout needs: our order ID, the amount as money in the
// currency's normal unit. No payment provider's types appear here. Unlike the source, the charge is async,
// so a test fake can wait inside it, and returns no PaymentResult, because this demo never branches on one.
public interface IPaymentGateway
{
    Task ChargeAsync(string orderId, decimal amount, string currency, CancellationToken cancellationToken);
}
