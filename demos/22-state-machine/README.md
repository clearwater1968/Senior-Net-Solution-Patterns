# 22 · State machine

## Quick memo: the essence of the pattern

An order has a life: it is placed, confirmed, shipped, delivered or cancelled. Which step may follow which is a business rule, and it belongs in one place. The one rule to remember: **if a move is not in the table, it can't happen.**

| From | Action | To |
|---|---|---|
| Placed | Confirm | Confirmed |
| Placed | Cancel | Cancelled |
| Confirmed | Ship | Shipped |
| Confirmed | Cancel | Cancelled |
| Shipped | Deliver | Delivered |

There are 20 pairs of status and action. These five are allowed, and the other 15 are refused without a line of code for any of them. With checks spread over methods it is the other way round: a forgotten check **allows** the move.

## What the demo shows

Both orders are confirmed, shipped and then cancelled.

| | Who decides | Cancel after shipping | Status afterwards |
|---|---|---|---|
| Naive: `NaiveOrder` | each method checks for itself, and `Cancel()` forgets | goes through | `Cancelled` |
| Correct: `Order` | the table in `OrderLifecycle` | `DomainException`, code `order-transition-not-allowed` | `Shipped` |

`Order.Status` has a private setter, and `Apply(OrderAction)` is the only method that uses it, so no caller can go around the table. A third test tries all 20 pairs.

Run: `dotnet test --project demos/22-state-machine/StateMachine.Tests`

[Pattern note](../../docs/patterns/22-state-machine.md) · [Guide row](../../PATTERN-GUIDE.md#business-rules--data) · [Proof test](StateMachine.Tests/ProofTests.cs)

## Diagrams

Red is the status that a forgotten check lets every order reach. Green is a status where the order's life ends.

### Without a state machine

`Confirm`, `Ship` and `Deliver` check the status first. `Cancel` never does, so an arrow leads to `Cancelled` from every status, even from an order the customer already has. The three marked "wrong" should be refused.

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Placed
    Placed --> Confirmed: Confirm
    Confirmed --> Shipped: Ship
    Shipped --> Delivered: Deliver
    Placed --> Cancelled: Cancel
    Confirmed --> Cancelled: Cancel
    Shipped --> Cancelled: Cancel (wrong)
    Delivered --> Cancelled: Cancel (wrong)
    Cancelled --> Cancelled: Cancel (wrong)

    classDef bad fill:#fee2e2,stroke:#dc2626,color:#111827
    classDef normal fill:#e0f2fe,stroke:#7dd3fc,color:#075985
    class Placed, Confirmed, Shipped, Delivered normal
    class Cancelled bad
```

### With a state machine

Each arrow is one row of the table. Nothing leaves `Delivered` or `Cancelled`, because no row starts there.

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Placed
    Placed --> Confirmed: Confirm
    Confirmed --> Shipped: Ship
    Shipped --> Delivered: Deliver
    Placed --> Cancelled: Cancel
    Confirmed --> Cancelled: Cancel
    Delivered --> [*]
    Cancelled --> [*]

    classDef final fill:#dcfce7,stroke:#16a34a,color:#111827
    classDef normal fill:#e0f2fe,stroke:#7dd3fc,color:#075985
    class Placed, Confirmed, Shipped normal
    class Delivered, Cancelled final
```

## How do I add a status?

Say customers may return a delivered order. The demo doesn't include this.

1. Add `Returned` to `OrderStatus` and `Return` to `OrderAction`.
2. Add one row to the table: `[(OrderStatus.Delivered, OrderAction.Return)] = OrderStatus.Returned`.
3. Add the same move to the expected moves in `ProofTests`, and to `OrderIn` the steps that reach `Returned`.

`Order` doesn't change. Every pair you didn't list is refused from the start: a returned order can't be shipped, and a placed order can't be returned. The test builds its pairs from the two enums, so it grows from 20 to 30 by itself, and it fails until step 3 is done.
