namespace Adapter;

// What checkout needs to know after a charge, in our words rather than a provider's.
// It holds only what business code acts on today; each adapter decides how its vendor's answer maps onto it.
public record PaymentResult(bool Succeeded);
