using Adapter.ZetaPay;

namespace Adapter;

// Puts ZetaPay behind our IPaymentGateway. This is the only class that knows ZetaPay's method and response shape.
public class ZetaPayGateway(ZetaPayApi api) : IPaymentGateway
{
    public PaymentResult Charge(string orderId, decimal amount, string currency)
    {
        var response = api.SubmitPayment(amount, currency, reference: orderId);

        // PATTERN: ZetaPay's Ok flag becomes our PaymentResult, so checkout reads every provider's answer the same way.
        return new PaymentResult(response.Ok);
    }
}
