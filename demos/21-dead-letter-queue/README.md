# 21 · Dead-letter queue

## Quick memo: the essence of the pattern

Some messages fail once and then succeed. Others can never succeed, however often you try. Trying again helps the first kind and blocks the queue with the second. The one rule to remember: **every retry needs a limit, and whatever reaches the limit needs a place to go.**

| Part | Job |
|---|---|
| `OrderPlacedConsumer` | acks a handled message; rejects a failed one, which puts it back and counts as a failed attempt |
| `NotificationQueue` | declares the queue with a limit of 2 retries, and the dead-letter queue next to it |
| RabbitMQ | counts the failed attempts and moves a message past the limit to the dead-letter queue |

## What the demo shows

Two `OrderPlaced` messages wait in the queue. The first can never be handled, and the second is fine.

| | A failed message is | The bad message | The good message |
|---|---|---|---|
| Naive: `NaiveOrderPlacedConsumer` | put back with `nack` | still being retried after 50 attempts | not handled |
| Correct: `OrderPlacedConsumer` + `NotificationQueue` | put back with `reject`, at most twice | in the dead-letter queue after 3 attempts | handled |

A third test shows why there are retries at all: a message that fails once is handled at the second attempt and never reaches the dead-letter queue.

Prerequisite: Docker Desktop (Linux containers) running.

Run: `dotnet test --project demos/21-dead-letter-queue/DeadLetterQueue.Tests`

[Pattern note](../../docs/patterns/21-dead-letter-queue.md) · [Guide row](../../PATTERN-GUIDE.md#integration--reliability) · [Proof test](DeadLetterQueue.Tests/ProofTests.cs)

## Diagrams

Both diagrams start with the bad message in front of the good one. The consumer takes one message at a time.

### Without a dead-letter queue

The failed message goes back to the front of the queue, so it is also the next one delivered. The good message never gets its turn.

```mermaid
sequenceDiagram
    participant Q as notifications queue
    participant C as NaiveOrderPlacedConsumer
    participant H as Handler

    Note over Q: bad, good
    loop without end
        Q->>C: bad message
        C->>H: HandleAsync
        H--xC: throws
        C->>Q: nack, put it back
        Note over Q: bad, good
    end
    Note over Q: the good message is never delivered
```

### With a dead-letter queue

RabbitMQ counts each reject. The third one is past the limit of 2, so the message moves to the dead-letter queue and the good one is next.

```mermaid
sequenceDiagram
    participant D as dead-letter queue
    participant Q as notifications queue
    participant C as OrderPlacedConsumer
    participant H as Handler

    Note over Q: bad, good
    loop 3 attempts
        Q->>C: bad message
        C->>H: HandleAsync
        H--xC: throws
        C->>Q: reject, count the failure
    end
    Note over Q: 3 failures, the limit is 2
    Q->>D: bad message, reason delivery_limit
    Note over Q: good
    Q->>C: good message
    C->>H: HandleAsync
    H-->>C: handled
    C->>Q: ack
```

## Why `reject` and not `nack`?

Both can put a message back, but they don't count the same. RabbitMQ 4.3 [changed that](https://www.rabbitmq.com/docs/quorum-queues#poison-message-handling):

| The consumer puts the message back with | [Up to RabbitMQ 4.2](https://www.rabbitmq.com/docs/4.2/quorum-queues#repeated-requeues) | From RabbitMQ 4.3 |
|---|---|---|
| `BasicNackAsync(tag, multiple: false, requeue: true)` | counts towards the limit | **doesn't count**, so the limit is never reached |
| `BasicRejectAsync(tag, requeue: true)` | counts towards the limit | counts towards the limit |

The two methods [mean different things](https://www.rabbitmq.com/docs/nack#reject-vs-nack): `reject` says "I tried and failed", and `nack` says "I didn't process this". To see the difference, swap the call in `OrderPlacedConsumer`: both `With_` tests fail, because nothing ever reaches the dead-letter queue.

What to do with the messages in the dead-letter queue is in the [note](../../docs/patterns/21-dead-letter-queue.md#trade-offs).
