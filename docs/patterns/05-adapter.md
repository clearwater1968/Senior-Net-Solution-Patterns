# 05 · Adapter

**Category:** Composition and configuration · **Demo:** [`demos/05-adapter/`](../../demos/05-adapter/) · **Guide:** [Integration & reliability](../../PATTERN-GUIDE.md#integration--reliability)

## In one sentence
Business code talks to an interface shaped by our domain, and one small class per vendor translates that interface into the vendor's SDK, so vendor types never leak in and switching provider is a wiring change.

## The problem
Checkout charges the customer through AcmePay. The obvious code calls `AcmePayClient` straight from `CheckoutService`: it builds an `AcmeChargeRequest`, converts the amount to cents and compares the answer to `"approved"`. It works, until finance negotiates better fees with ZetaPay, which takes a `decimal`, plain arguments and answers with `Ok` plus a transaction ID. Now every place that pays has to be rewritten, and every test of checkout needs AcmePay to run. Nothing fails loudly; the vendor's shape has simply become our shape.

## How it looks in .NET
- `IPaymentGateway.Charge(orderId, amount, currency)` returns our own `PaymentResult`; `CheckoutService` takes only `IPaymentGateway`.
- `AcmePayGateway` and `ZetaPayGateway` each wrap one vendor client (`AcmePay/`, `ZetaPay/`, in the vendors' own namespaces) and are the only classes that name it. DI picks one: `services.AddSingleton<IPaymentGateway, AcmePayGateway>()`.
- In the demo: the `// PATTERN:` lines are the cents conversion and status mapping in `AcmePayGateway` and the `Ok` mapping in `ZetaPayGateway`.

```csharp
public class AcmePayGateway(AcmePayClient client) : IPaymentGateway
{
    public PaymentResult Charge(string orderId, decimal amount, string currency)
    {
        var amountInCents = (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

        var status = client.CreateCharge(new AcmeChargeRequest(orderId, amountInCents, currency));

        return new PaymentResult(status == AcmePayClient.StatusApproved);
    }
}
```

## Trade-offs
- One more interface and one class per vendor. Worth it for every dependency you don't control; not worth it for your own code.
- The interface must be shaped by your domain, not copied from the first vendor. If `IPaymentGateway` took cents because AcmePay does, ZetaPay's adapter would have to convert back, and the abstraction would leak.
- Translation is where bugs hide. Cents assume two decimal places: yen has none and some currencies have three, so a real adapter looks up the minor unit per currency. Rounding must be chosen on purpose (here away from zero); a plain `(long)` cast silently drops a fraction of a cent.
- The adapter decides what to drop: ZetaPay's transaction ID is ignored because checkout does not use it yet. Adding it later changes `PaymentResult` and every adapter.

## When NOT to use it
- There is only ever one implementation and it is your own code: an interface adds a file and nothing else.
- Several vendor calls make up one business step (create customer, attach card, charge): that is a **Facade**, one method hiding a sequence of calls. It often lives in the same adapter class, but the reason is simplicity, not translation.
- A whole foreign model (an ERP, a legacy system) would leak into your domain: that is an anti-corruption layer, a larger translation boundary with its own model.

## Junior vs senior vs architect view
- **Junior:** calls the vendor SDK where it is needed and passes its types around.
- **Senior:** defines the interface in domain terms, keeps each vendor's types and units inside one adapter, and swaps providers in DI.
- **Architect:** treats every external system as a port with adapters, and decides where an adapter is enough and where an anti-corruption layer is needed.

## Interview questions
1. **Adapter vs facade?** An adapter changes one interface into another the client expects; a facade gives one simple interface over several calls or subsystems. Wrappers over third-party SDKs are often a bit of both.
2. **Adapter vs decorator?** A decorator keeps the same interface and adds behaviour (#4); an adapter changes the interface.
3. **Who owns the interface?** The consumer: it lives with the business code and is shaped by it, not by the vendor. That is what lets the vendor be swapped.
4. **How do you test code that charges a card?** Against `IPaymentGateway` with a fake, and the adapter itself with a few tests against the vendor's sandbox or a recorded fake.

## Proof in this repo
`ProofTests.Without_adapter_checkout_depends_on_AcmePay_types` checks by reflection that `NaiveCheckoutService`'s constructor takes `AcmePayClient`, so ZetaPay cannot be used without editing it, and that a charge works only through AcmePay (4999 cents for 49.99 EUR). `ProofTests.With_adapter_switching_provider_is_a_one_line_DI_change` checks that `CheckoutService` takes only `IPaymentGateway`, then builds two service collections that differ only in the `IPaymentGateway` registration: the same `Pay` call succeeds in both, AcmePay records 4999 cents and ZetaPay records 49.99.

## Learn more
- [Refactoring.Guru: Adapter](https://refactoring.guru/design-patterns/adapter)
- [Refactoring.Guru: Facade](https://refactoring.guru/design-patterns/facade)
- [Azure: Anti-Corruption Layer](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer)
