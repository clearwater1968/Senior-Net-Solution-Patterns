using Adapter.AcmePay;

namespace Adapter;

// Puts AcmePay behind our IPaymentGateway. This is the only class that knows AcmePay's request type,
// its cents unit and its status strings; if AcmePay changes its SDK, this is the class that changes.
public class AcmePayGateway(AcmePayClient client) : IPaymentGateway
{
    public PaymentResult Charge(string orderId, decimal amount, string currency)
    {
        // PATTERN: our decimal amount becomes AcmePay's whole cents here and nowhere else, so business code never learns AcmePay's unit.
        // Rounded rather than cast, because a cast would silently drop a fraction of a cent instead of rounding it.
        var amountInCents = (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

        var status = client.CreateCharge(new AcmeChargeRequest(orderId, amountInCents, currency));

        // PATTERN: AcmePay's status string becomes our PaymentResult; any status but "approved" is a failed payment.
        return new PaymentResult(status == AcmePayClient.StatusApproved);
    }
}
