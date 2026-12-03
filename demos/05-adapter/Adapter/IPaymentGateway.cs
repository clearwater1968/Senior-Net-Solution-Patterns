namespace Adapter;

// Charging a customer, shaped by what checkout needs: our order ID, the amount as money in the
// currency's normal unit, and a result in our own words. No payment provider's types appear here.
public interface IPaymentGateway
{
    PaymentResult Charge(string orderId, decimal amount, string currency);
}
