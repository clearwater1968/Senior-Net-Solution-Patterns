namespace Idempotency;

// The body of POST /payments: what to charge for which order.
public sealed record PaymentRequest(string OrderId, decimal Amount, string Currency);

// The body of the 201: the ID the caller keeps for this payment.
public sealed record PaymentCreated(Guid PaymentId);
