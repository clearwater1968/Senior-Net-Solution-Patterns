# 03 · Strategy

**Category:** Composition and configuration · **Demo:** [`demos/03-strategy/`](../../demos/03-strategy/) · **Guide:** [Business rules & data](../../PATTERN-GUIDE.md#business-rules--data)

## In one sentence
Each variant of a business rule lives in its own class behind one interface, and the caller picks one at runtime, so a new variant is a new class instead of another branch in existing code.

## The problem
`PriceCalculator` applies a discount by customer type: Regular pays full price, Gold gets 10% off. The first version is a `switch` with a `default` that charges full price. Sales signs its first Wholesale customer (20% off). Nobody edits the `switch`, nothing fails, and every Wholesale order is quietly overcharged until the customer complains. Each new type means reopening a method that already works, and the `switch` grows with every rule.

## How it looks in .NET
- `IDiscountStrategy` exposes `CustomerType` and `Apply(subtotal)`; `RegularDiscount` and `GoldDiscount` implement it.
- Every strategy is registered as `IDiscountStrategy`; DI hands them all to `PriceCalculator` as `IEnumerable<IDiscountStrategy>`.
- In the demo: the `// PATTERN:` line is the lookup in `PriceCalculator.Price`; `AddPricing` registers the rules. The naive `switch` is in `Strategy.Tests/Naive/`, and the new `WholesaleDiscount` lives in the test project to show nothing in the demo changes.

```csharp
services.AddSingleton<IDiscountStrategy, RegularDiscount>();
services.AddSingleton<IDiscountStrategy, GoldDiscount>();
services.AddSingleton<IDiscountStrategy, WholesaleDiscount>();   // the new type: one line

public class PriceCalculator(IEnumerable<IDiscountStrategy> strategies)
{
    // Two strategies for one customer type throw here, when the calculator is built.
    private readonly Dictionary<string, IDiscountStrategy> _strategiesByCustomerType =
        strategies.ToDictionary(s => s.CustomerType);

    public decimal Price(string customerType, decimal subtotal)
    {
        if (!_strategiesByCustomerType.TryGetValue(customerType, out var strategy))
        {
            throw new InvalidOperationException($"No discount strategy is registered for customer type '{customerType}'.");
        }

        return strategy.Apply(subtotal);
    }
}
```

## Trade-offs
- More types to navigate: three small classes and a registration replace one readable `switch`. The whole rule set is no longer on one screen.
- The lookup must decide what an unknown type means. The demo throws; a silent fallback rebuilds the naive bug.
- Keyed services (`AddKeyedSingleton<IDiscountStrategy, GoldDiscount>("Gold")`, .NET 8+) are an alternative lookup: no dictionary, but the key lives in the registration instead of on the class, and duplicates go unnoticed. The demo's dictionary throws when the calculator is built if two strategies claim one customer type; two keyed registrations for `"Gold"` raise no error (not even with `ValidateOnBuild`), and resolving the key quietly returns the last one registered.

## When NOT to use it
- Two or three stable variants that never change: a `switch` expression is clearer.
- The variants differ only in data (a percentage per type): store the rates in a table or options, not one class each.

## Junior vs senior vs architect view
- **Junior:** writes a `switch` or a base class with overrides, and edits it for every new type. Grows out of [Factory Method](00-prerequisites.md#factory-method) and [Template Method](00-prerequisites.md#template-method).
- **Senior:** puts each rule behind one interface, registers the rules in DI, and makes a missing rule fail loudly.
- **Architect:** decides which rules are code (strategies) and which are data or configuration that the business can change without a release, possibly per tenant.

## Interview questions
1. **Strategy vs Template Method?** Template Method varies a step through inheritance, fixed at compile time; Strategy injects the varying behaviour (composition), so it can be chosen at runtime and combined freely.
2. **How do you pick a strategy at runtime in .NET?** Inject `IEnumerable<IStrategy>` and select by a property, use keyed services, or use a small factory.
3. **How does Strategy relate to the Open/Closed Principle?** New behaviour is a new class; existing, tested code stays closed to modification.
4. **What happens when no strategy matches?** Decide explicitly: throw, or register a deliberate default strategy. Never fall through silently.

## Proof in this repo
`ProofTests.Without_strategy_new_customer_type_silently_pays_full_price` prices a `"Wholesale"` order through `NaivePriceCalculator`: it pays the full subtotal with no error. `ProofTests.With_strategy_new_customer_type_is_added_by_registering_one_class` calls `AddPricing()` plus one registration of `WholesaleDiscount`: `PriceCalculator` gives 20% off with no change to demo code. `DiscountStrategyTests` checks Regular and Gold one by one.

## Learn more
- [Refactoring.Guru: Strategy](https://refactoring.guru/design-patterns/strategy)
- [MS Docs: Keyed services](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection#keyed-services)
