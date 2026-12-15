// Copied from demos/05-adapter: async here, so a test fake can wait inside a charge, and with no PaymentResult,
// because this demo never branches on it.
namespace Idempotency;

// Charging a customer, shaped by what checkout needs: our order ID, the amount as money in the
// currency's normal unit. No payment provider's types appear here.
public interface IPaymentGateway
{
    Task ChargeAsync(string orderId, decimal amount, string currency, CancellationToken cancellationToken);
}
