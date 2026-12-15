namespace Resilience;

// Pays for an order. It catches nothing: a payment that still fails after the handler's retries,
// or is refused by an open circuit, reaches the caller as the exception that failed the order.
public class CheckoutService(PaymentApiClient paymentApi)
{
    public Task Checkout(Guid orderId, decimal total) => paymentApi.Pay(orderId, total);
}
