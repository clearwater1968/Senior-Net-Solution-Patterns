# 22 · State machine (order lifecycle)

**Category:** Domain and data · **Demo:** [`demos/22-state-machine/`](../../demos/22-state-machine/) · **Guide:** [Business rules & data](../../PATTERN-GUIDE.md#business-rules--data)

## In one sentence
One table lists every allowed move from one status to the next, and the order refuses any other, so a forgotten rule blocks a move instead of letting it through.

## The problem
An order has a `Status` and a method per action. `Confirm()`, `Ship()` and `Deliver()` each check the status before they change it; `Cancel()` was written on another day and just sets `Cancelled`. A customer cancels an order that left the warehouse this morning: the call succeeds, the order says `Cancelled`, the refund goes out, and the parcel arrives anyway. There is no error to find, because the only thing wrong is a check that isn't there.

## How it looks in .NET
- **The table:** `OrderLifecycle` holds a dictionary from `(OrderStatus, OrderAction)` to the next `OrderStatus`, with five rows. It is the `// PATTERN:` line. `Next(from, action)` returns the new status or throws `DomainException` with the code `order-transition-not-allowed`.
- **The entity:** `Order.Status` has a private setter, and `Apply(OrderAction)` is the only way to change it. `Next` throws before the assignment, so a refused order keeps its status.
- **Next to #11:** the aggregate guards the order's *data* (no new lines after confirming); this table guards its *life* (which step may follow which). A real `Order` has both.

```csharp
private static readonly Dictionary<(OrderStatus From, OrderAction Action), OrderStatus> Moves = new()
{
    [(OrderStatus.Placed, OrderAction.Confirm)] = OrderStatus.Confirmed,
    [(OrderStatus.Placed, OrderAction.Cancel)] = OrderStatus.Cancelled,
    [(OrderStatus.Confirmed, OrderAction.Ship)] = OrderStatus.Shipped,
    [(OrderStatus.Confirmed, OrderAction.Cancel)] = OrderStatus.Cancelled,
    [(OrderStatus.Shipped, OrderAction.Deliver)] = OrderStatus.Delivered,
};
public static OrderStatus Next(OrderStatus from, OrderAction action) =>
    Moves.TryGetValue((from, action), out var to) ? to
        : throw new DomainException("order-transition-not-allowed", $"{action} is not allowed while the order is {from}.");

public void Apply(OrderAction action) => Status = OrderLifecycle.Next(Status, action); // on Order
```

## Trade-offs
- **One table or `if` checks per method.** With checks, a new status means opening every method and deciding again, and a missed one allows the move. With the table it is one row per new move, reviewed on one screen, and a missed one refuses the move. The price is a general `Apply(action)` where `Cancel()` would read better; a one-line `Cancel() => Apply(OrderAction.Cancel)` gives that back.
- **A table or a class per state (GoF State).** The table says only *whether* a move is allowed. When the *behaviour* differs per status (a cancel is free before confirming and costs a fee after), a [class per state](https://refactoring.guru/design-patterns/state) keeps each status's code together, at the cost of a class for each. [Stateless](https://github.com/dotnet-state-machine/stateless) is a library in between: configured moves plus guards and entry/exit actions.
- **Storing it.** With EF Core, `HasConversion<string>()` saves the status as its name ([Learn](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions#pre-defined-conversions)). Saved as a number, a status added in the middle of the enum shifts the ones after it, because by default values [follow the definition order](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/enum), and old rows change meaning. The table guards `Apply` only: a hand-written SQL `UPDATE` goes around it.
- **Two people at once.** One loads a confirmed order and ships it while another loads it and cancels it. Each move is allowed on the copy it was checked against, so the last save wins. The table can't see this; a concurrency token (#15) makes the second save throw [`DbUpdateConcurrencyException`](https://learn.microsoft.com/en-us/ef/core/saving/concurrency#optimistic-concurrency).
- **Throw or return a `Result`.** Throwing means a caller can't miss the refusal. But a late cancel is an expected outcome, so the application service catches the exception and returns a Conflict `Result`, as #11's `OrderService` does, and the edge maps it to a 409 as in #8: the request [conflicts with the current state of the resource](https://www.rfc-editor.org/rfc/rfc9110.html#name-409-conflict).

## When NOT to use it
- Two statuses and one rule, such as "confirmed or not": a `bool` and one check in the aggregate (#11) are shorter than a table.
- A label people may set freely, such as "priority" or "colour": there is no forbidden move, so there is nothing to guard.

## Junior vs senior vs architect view
- **Junior:** gives the order a public `Status` and checks it with an `if` wherever someone remembers.
- **Senior:** puts the allowed moves in one table behind a private setter, and tests every pair of status and action, not only the allowed ones.
- **Architect:** sees the same shape across services. A saga can be seen as a state machine whose moves are local transactions in several services. In its orchestrated form, a central orchestrator [stores and interprets the state of each task](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga#orchestration), and a failed step leads to compensating transactions instead of a refusal.

## Interview questions
1. **How do you stop a shipped order from being cancelled?** One table of allowed moves that the entity checks on every change, and a private setter so nothing can skip it. Shipped + Cancel isn't in the table, so it is refused.
2. **Why is that better than an `if` in `Cancel()`?** The `if` fixes one method. The table changes the default: what nobody thought of is refused, and all the rules can be read, reviewed and tested in one place.
3. **When would you use the GoF State pattern instead?** When each status behaves differently, not only allows different moves. For a list of allowed moves, a class per status is more code for the same answer.
4. **The table allows both moves and two users act at once. What happens?** Both pass, because each checks its own copy, and the last save wins. Add a concurrency token (#15): the second save fails, and after a reload the table gives the right answer.
5. **What should the API return for a refused move?** 409 with a stable code such as `order-transition-not-allowed`. The request is well formed, but the order's current status doesn't allow it.

## Proof in this repo
`ProofTests.Without_state_machine_a_shipped_order_can_be_cancelled` confirms, ships and cancels a `NaiveOrder`, which ends as `Cancelled`. `ProofTests.With_state_machine_a_shipped_order_cannot_be_cancelled` takes the same steps with `Order`: the cancel throws `DomainException` and the status is still `Shipped`. The extra test `ProofTests.With_state_machine_only_the_listed_moves_are_allowed` runs all 20 pairs: five reach the expected status, and 15 are refused with the status unchanged. It writes out the five moves itself, so a row added to the table by mistake makes it fail. No test touches a database or an API, so storage, concurrency and the 409 are covered by this note only.

## Learn more
- [Refactoring.Guru: State](https://refactoring.guru/design-patterns/state)
- [Stateless (GitHub)](https://github.com/dotnet-state-machine/stateless)
- [Azure Architecture Center: Saga](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga)
