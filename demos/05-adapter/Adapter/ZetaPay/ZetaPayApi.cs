// A stand-in for a second payment provider's SDK package, deliberately shaped unlike AcmePay's:
// a decimal amount instead of cents, plain arguments instead of a request object,
// and an Ok flag with a transaction ID instead of a status string.
namespace Adapter.ZetaPay;

public record ZetaPayment(string Reference, decimal Amount, string Currency);

public record ZetaPaymentResponse(bool Ok, string? TransactionId);

// This fake accepts every payment and keeps what it received, so tests can check the amount that reached the provider.
public class ZetaPayApi
{
    private readonly List<ZetaPayment> _payments = [];

    public IReadOnlyList<ZetaPayment> Payments => _payments;

    public ZetaPaymentResponse SubmitPayment(decimal amount, string currency, string reference)
    {
        _payments.Add(new ZetaPayment(reference, amount, currency));
        return new ZetaPaymentResponse(Ok: true, TransactionId: $"ZP-{_payments.Count:D6}");
    }
}
