// A stand-in for a payment provider's SDK package. Its namespace is the vendor's, not ours,
// because in a real app these types arrive from a NuGet package we do not control.
namespace AcmePay;

// AcmePay wants the amount in the currency's minor unit (cents) as a whole number.
public record AcmeChargeRequest(string MerchantReference, long AmountInCents, string CurrencyCode);

// AcmePay's client: it takes a request object and answers with a status string.
// This fake approves every charge and keeps what it received, so tests can check the amount that reached the provider.
public class AcmePayClient
{
    // The one status that means the money was taken; any other status ("declined", "error", ...) means it was not.
    public const string StatusApproved = "approved";

    private readonly List<AcmeChargeRequest> _charges = [];

    public IReadOnlyList<AcmeChargeRequest> Charges => _charges;

    public string CreateCharge(AcmeChargeRequest request)
    {
        _charges.Add(request);
        return StatusApproved;
    }
}
