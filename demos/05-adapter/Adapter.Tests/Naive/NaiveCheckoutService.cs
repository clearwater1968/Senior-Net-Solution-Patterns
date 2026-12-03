using Adapter.AcmePay;

namespace Adapter.Tests.Naive;

// The obvious first version: checkout calls the payment provider's SDK directly.
// AcmePay's client, request type, cents unit and status strings now live in business code,
// so moving to another provider means rewriting checkout, and testing it means AcmePay.
public class NaiveCheckoutService(AcmePayClient acmePay)
{
    public PaymentResult Pay(string orderId, decimal amount, string currency)
    {
        var request = new AcmeChargeRequest(orderId, (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero), currency);
        var status = acmePay.CreateCharge(request);
        return new PaymentResult(status == AcmePayClient.StatusApproved);
    }
}
