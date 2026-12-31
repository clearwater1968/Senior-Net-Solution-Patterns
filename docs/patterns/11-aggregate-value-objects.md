# 11 · Aggregate & value objects

**Category:** Domain and data · **Demo:** [`demos/11-aggregate-value-objects/`](../../demos/11-aggregate-value-objects/) · **Guide:** [Business rules & data](../../PATTERN-GUIDE.md#business-rules--data)

## In one sentence
The business rules live inside the model: value objects such as `Quantity` and `Money` replace raw primitives and refuse invalid values when they are built, and an aggregate root such as `Order` is the only way to change its parts, so it can refuse any change that breaks the order's rules.

## The problem
An `Order` with public setters, a public `List<OrderLine>` and an `int Quantity` is what most people write first. Each endpoint is meant to check "quantity above zero" and "not confirmed yet" before it touches the order, and one forgets. Now a confirmed order holds a line for −1 keyboards plus one more for 1 keyboard, and its total is 0: the warehouse ships a free keyboard and nobody sees an error. The rules exist, but only in the callers that remembered them.

## How it looks in .NET
- **Value objects:** `Quantity` and `Money` are `readonly record struct`s with a validating constructor. `record` gives [value equality](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record#value-equality): `new Money(10m, "EUR") == new Money(10m, "EUR")` is `true`, with no `Equals` to write. `Money` also refuses to add two currencies.
- **Aggregate root:** `Order` keeps its lines in a private list, shows them as `IReadOnlyList<OrderLine>`, and changes them only through `AddLine(...)` and `Confirm()`. `Total` sums the lines' `Money`.
- **Broken rule:** `AddLine` after `Confirm()` throws `DomainException` with the code `order-already-confirmed`. That guards the order's data; which status may follow which is a state machine's job ([#22](22-state-machine.md)).
- **The bridge:** `OrderService.AddLine` catches `DomainException` and returns `Result<Order>.Failure` with a Conflict-kind `Error`, so callers get #8's result style. `Result.cs` is copied from `demos/08-result`.
- `// PATTERN:` lines: the guard in `Quantity`'s constructor, the confirmed check in `Order.AddLine`, and the `catch` in `OrderService`.

```csharp
public readonly record struct Quantity
{
    public Quantity(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value); // 0 and -1 never exist
        Value = value;
    }
    public int Value { get; }
}

public void AddLine(string productId, Quantity quantity, Money unitPrice) // on Order
{
    if (IsConfirmed) throw new DomainException("order-already-confirmed", $"Order {Id} is already confirmed.");
    _lines.Add(new OrderLine(productId, quantity, unitPrice));
}
```

## Trade-offs
- **An exception on an expected path.** A confirmed order refusing a line is a normal business outcome, and #8 exists to avoid throwing for those. The domain still throws because a method like `AddLine` has no other way to stop a caller that ignored the rule. The application service pays one throw per refusal and turns it back into a `Result`. The alternative is a model that returns `Result` itself, which makes every domain method noisier.
- **Or map it at the edge.** Instead of catching in each service, let `DomainException` reach #10's global handler and map it to 409 there. Less code per service, but the handler must know the domain's exceptions and the failure is invisible in the service's signature.
- **More types and more mapping.** Every primitive that becomes a value object needs mapping at the JSON and database edges (#13), and every change goes through a method instead of a setter.
- **Structs have a back door.** `default(Quantity)` and `new Quantity()` skip the validating constructor and give 0 ([Learn: struct default values](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/struct#struct-initialization-and-default-values)). A `record class` closes it at the cost of an allocation.

## When NOT to use it
- **CRUD screens:** when the "rules" are "this field is required", an aggregate only adds ceremony. Validate the input (#7) and save it.
- A read model or report: queries don't change state, so there is nothing to guard (#6).

## Junior vs senior vs architect view
- **Junior:** puts the rules in controllers or services and keeps the entities as bags of public properties.
- **Senior:** moves the rules into the model, so an invalid order can't be built, and tests them with plain unit tests and no database.
- **Architect:** draws aggregate boundaries around what must be consistent in one transaction, and lets aggregates refer to each other only by ID.

## Interview questions
1. **What is an aggregate?** A cluster of objects changed as one unit, with one root (`Order`) as the only entry point. The root guards the invariants of the whole cluster, and one transaction saves one aggregate.
2. **Value object or entity?** A value object has no identity: two `Money(10, "EUR")` are the same thing, and it is immutable. An entity has an identity that stays while its data changes, like an order with its `Id`.
3. **Why not validate in the controller?** Every caller would have to remember. In the model, the rule runs on every path, including message consumers and background jobs.
4. **Throw or return a Result from the domain?** Throwing keeps domain methods clean and makes a broken rule impossible to ignore; a Result makes the failure part of the signature. A common split is: throw in the domain, translate to a Result in the application service.
5. **How big should an aggregate be?** As small as the rules allow: big aggregates mean big locks and more concurrency conflicts (#15).

## Proof in this repo
`ProofTests.Without_aggregate_an_order_can_reach_invalid_state` builds a `NaiveOrder`: a line with quantity −1 goes in, the order is confirmed, another line goes in, and the confirmed order totals 0. `ProofTests.With_aggregate_invalid_order_state_cannot_be_created` shows `new Quantity(-1)` and `new Quantity(0)` throw `ArgumentOutOfRangeException`, and `Order.AddLine` after `Confirm()` throws `DomainException`, leaving the order with its one line. The extra test `ProofTests.Order_service_returns_conflict_result_instead_of_throwing` shows the service returns a failure `Result` with kind Conflict and code `order-already-confirmed`, and nothing reaches the caller as an exception. No test touches a database.

## Learn more
- [MS e-book: DDD & CQRS patterns](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/)
- [MS e-book: Implement value objects](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects)
- [Learn: Records, value equality](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record#value-equality)
