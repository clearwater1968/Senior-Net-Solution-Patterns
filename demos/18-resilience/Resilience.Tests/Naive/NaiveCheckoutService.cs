namespace Resilience.Tests.Naive;

// Checkout over a plain HttpClient: the same payment call, but no resilience handler in front of it,
// so the first 503 is the customer's failed order.
public class NaiveCheckoutService(HttpClient plainHttpClient)
{
    public Task Checkout(Guid orderId, decimal total) => new PaymentApiClient(plainHttpClient).Pay(orderId, total);
}
