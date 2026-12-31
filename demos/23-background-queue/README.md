# 23 · Background queue

## Quick memo: the essence of the pattern

Placing an order shouldn't wait for the confirmation email, so the email is sent in the background. The one rule to remember: **background work needs an owner that the host knows about.** At shutdown the host waits for its hosted services, and a task you started yourself isn't one.

| Part | Job |
|---|---|
| `PlaceOrder` | puts the order on the queue and returns |
| `EmailQueue` | holds a limited number of orders; when it is full, the caller waits |
| `EmailWorker` | sends the emails one by one; at shutdown it closes the queue and finishes what is in it |

## What the demo shows

Three orders are placed while the email sender is held, and then the host is told to stop.

| | Who owns the email | The host at shutdown | Sent when the host has stopped |
|---|---|---|---|
| Naive: `NaivePlaceOrder` | nobody: `_ = Task.Run(...)` | stops at once | 0 of 3 |
| Correct: `PlaceOrder` + `EmailWorker` | the worker, a `BackgroundService` | waits for the worker | 3 of 3, in order |

Two more tests cover the edges: a full queue makes the caller wait, and one failed email doesn't stop the ones behind it.

Run: `dotnet test --project demos/23-background-queue/BackgroundQueue.Tests`

[Pattern note](../../docs/patterns/23-background-queue.md) · [Guide row](../../PATTERN-GUIDE.md#integration--reliability) · [Proof test](BackgroundQueue.Tests/ProofTests.cs)

## Diagrams

Both diagrams show a shutdown with three emails waiting.

### Without a background queue

The three tasks run, but the host has no link to them. It has nothing to wait for, so it stops first.

```mermaid
sequenceDiagram
    participant P as NaivePlaceOrder
    participant H as Host
    participant T as Three loose tasks
    participant E as Email sender

    P-)T: Task.Run, three times
    T->>E: SendAsync (orders 1, 2 and 3)
    Note over E: slow, nothing sent yet
    Note over H: shutdown begins
    H->>H: StopAsync finds no worker to wait for
    Note over H: stopped
    Note over T,E: the process ends, all three emails are lost
```

### With a background queue

The worker belongs to the host. Its `StopAsync` closes the queue, and the host waits until the worker has emptied it.

```mermaid
sequenceDiagram
    participant P as PlaceOrder
    participant Q as EmailQueue
    participant H as Host
    participant W as EmailWorker
    participant E as Email sender

    P->>Q: EnqueueAsync, three times
    W->>Q: read order 1
    W->>E: SendAsync (order 1)
    Note over E: slow, nothing sent yet
    Note over H: shutdown begins
    H->>W: StopAsync
    W->>Q: Complete, no new emails
    Note over H: waits for the worker
    E-->>W: order 1 sent
    loop orders 2 and 3
        W->>Q: read the next order
        W->>E: SendAsync
        E-->>W: sent
    end
    Q-->>W: completed and empty
    W-->>H: ExecuteAsync has finished
    Note over H: stopped, all three emails are sent
```

## Why doesn't the worker use `stoppingToken`?

Because the emails still in the queue would be at risk. The token fires [when the worker's `StopAsync` is called](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services#backgroundservice-base-class), which is exactly when they have to go out. The [queue sample on Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/extensions/queue-service) uses the token in both places below, which suits work that may be dropped. The demo doesn't include these variants.

| Where the token is used | What happens to the waiting emails |
|---|---|
| `while (!stoppingToken.IsCancellationRequested)` around the reads | the email being sent goes out, then the loop ends and the rest stay in the queue |
| `SendAsync(orderId, stoppingToken)` | a sender that honours the token gives up the email it is sending, and each later one gets a token that has already fired |

To see the second one, pass `stoppingToken` to `SendAsync` in `EmailWorker`: the shutdown test fails. What ignoring the token costs is in the [note](../../docs/patterns/23-background-queue.md#trade-offs).
