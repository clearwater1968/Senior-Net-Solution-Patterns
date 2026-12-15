namespace Idempotency;

// The confirmation Notifications sends a customer for an order. A duplicate is a second email.
public sealed record Notification(Guid Id, Guid OrderId, string Text);
