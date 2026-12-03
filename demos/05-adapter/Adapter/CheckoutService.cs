namespace Adapter;

// Business code for paying an order. It knows only IPaymentGateway, so it is the same
// whichever provider takes the money, and a test can hand it any gateway it likes.
public class CheckoutService(IPaymentGateway gateway)
{
    public PaymentResult Pay(string orderId, decimal amount, string currency) =>
        gateway.Charge(orderId, amount, currency);
}
