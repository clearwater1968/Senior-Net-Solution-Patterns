# 05 · Adapter

Shows `CheckoutService` paying an order through our own `IPaymentGateway`, with AcmePay and ZetaPay each behind their own adapter. Swapping provider is one DI line; the naive checkout that calls AcmePay directly cannot switch.

Run: `dotnet test --project demos/05-adapter/Adapter.Tests`

[Pattern note](../../docs/patterns/05-adapter.md) · [Guide row](../../PATTERN-GUIDE.md#integration--reliability) · [Proof test](Adapter.Tests/ProofTests.cs)
