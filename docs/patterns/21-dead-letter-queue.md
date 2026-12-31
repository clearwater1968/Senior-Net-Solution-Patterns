# 21 · Dead-letter queue and retry limit

**Category:** Integration and reliability · **Demo:** [`demos/21-dead-letter-queue/`](../../demos/21-dead-letter-queue/) · **Guide:** [Integration & reliability](../../PATTERN-GUIDE.md#integration--reliability)

## In one sentence
Count the failed attempts at a message and, past a limit, move it to a separate queue, so one message that can never succeed doesn't block the ones behind it and isn't lost either.

## The problem
Notifications reads `OrderPlaced` from a queue and emails the customer. One message can never be handled: its order was deleted, or a field is missing. The consumer does the obvious thing and puts it back. RabbitMQ returns it [to its original position, if possible](https://www.rabbitmq.com/docs/nack#usage), so it is also the next message delivered, and it fails again. Every customer behind it waits for an email that doesn't come, while the consumer looks busy and healthy. A retry is right for a **temporary failure**, such as an email server that is down for a moment. A message that **can never succeed** has to be set aside.

## How it looks in .NET
- **The queues:** `NotificationQueue` declares `{name}.dead`, and `{name}` with `x-delivery-limit` = 2 and the dead-letter arguments: the first `// PATTERN:` line. The empty exchange name is the default exchange, which routes to the queue named by the routing key.
- **The consumer:** `OrderPlacedConsumer` acks after handling and rejects when the handler throws: the second `// PATTERN:` line.
- **The limit counts retries.** A message moves when it is [redelivered more times than the limit](https://www.rabbitmq.com/docs/quorum-queues#poison-message-handling), so 2 means three attempts. It arrives with `x-first-death-reason` = `delivery_limit`, which the client hands over as bytes.
- **Reject, not nack.** Up to RabbitMQ 4.2 [both counted towards the limit](https://www.rabbitmq.com/docs/4.2/quorum-queues#repeated-requeues). [From 4.3 a nack doesn't](https://www.rabbitmq.com/docs/quorum-queues#poison-message-handling), so a consumer that nacks gets the message back without end, whatever the limit.
- **A quorum queue,** because classic queues [don't support poison message handling](https://www.rabbitmq.com/docs/classic-queues), which is what the limit belongs to.

```csharp
try
{
    var orderPlaced = JsonSerializer.Deserialize<OrderPlaced>(delivery.Body.Span)!;
    await handler.HandleAsync(orderPlaced, delivery.CancellationToken);
}
catch
{
    await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: true, delivery.CancellationToken);
    return;
}
await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, delivery.CancellationToken);
```

## Trade-offs
- **Somebody must watch it.** A dead-letter queue that nobody reads is a slow way to lose messages. Alert when it isn't empty, fix the cause, then replay. The headers say that the limit was reached, not why, so the consumer should log the exception.
- **A replay delivers the message again,** and an attempt may have done half its work before it failed. Handlers must be idempotent (#17). The replayed message also arrives after newer ones, which matters if the order of events does.
- **Retries here are immediate,** so three attempts can be over before a short outage is. RabbitMQ's [delayed retry](https://www.rabbitmq.com/docs/quorum-queues#delayed-retry) (4.3 and later, quorum queues) is off by default; turned on, it can wait longer after each failure, up to a maximum.
- **The limit exists even if you don't set it.** Since RabbitMQ 4.0 it [defaults to 20 on a quorum queue](https://www.rabbitmq.com/docs/quorum-queues#poison-message-handling), and without a dead-letter queue a message past it is dropped. A consumer that crashes or loses its connection with an unacked message [also adds to the count](https://www.rabbitmq.com/docs/quorum-queues#when-is-delivery-count-incremented).
- **Policies in production.** RabbitMQ [strongly recommends against](https://www.rabbitmq.com/docs/dlx#using-optional-queue-arguments) hardcoding these arguments: a policy can change at any time, while changed arguments mean deleting the queue and declaring it again. The demo uses arguments to keep everything in one file.
- **The move itself can lose a message.** By default it is [at most once](https://www.rabbitmq.com/docs/quorum-queues#dead-lettering). `dead-letter-strategy` = `at-least-once` closes that gap, needs `overflow` = `reject-publish` and costs memory and CPU.
- **Prefetch decides how much one message blocks.** It [caps how many unacknowledged messages](https://www.rabbitmq.com/docs/confirms#channel-qos-prefetch) a consumer holds. At 1 with one consumer, as here, the failing message takes the only place. It follows that with more places others can get past it, while the bad one still goes round and takes up one of them.

## When NOT to use it
- The order of messages must hold: setting one aside lets later ones overtake it. Stop and alert instead.
- Losing the message is fine, such as a metrics ping: ack it and log the failure.
- The whole dependency is down. Every message then fails, and a short limit empties the queue into the dead-letter queue. Use delayed retry, or pause the consumer (#18).

## Junior vs senior vs architect view
- **Junior:** catches the exception and puts the message back, which works until the first message that can never succeed.
- **Senior:** separates temporary from permanent failures, sets a limit, checks that a failure really counts towards it, and makes the handler safe to replay.
- **Architect:** gives every queue a dead-letter queue, an alert and an owner. Applies the same idea elsewhere: the outbox relay (#16) needs an attempts column and a "failed" status, or one bad row blocks the rows behind it. Knows the built-in versions: MassTransit moves a failed message to an [`_error` queue](https://masstransit.massient.com/documentation/concepts/exceptions), and every Azure Service Bus queue [comes with a dead-letter queue](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-dead-letter-queues).

## Interview questions
1. **What is a poison message?** One that makes its consumer fail every time. Put back without a limit, it is retried for ever and can block everything behind it.
2. **`basic.reject` or `basic.nack`?** Reject with `requeue: true` when processing failed: it counts towards the delivery limit. From RabbitMQ 4.3 a nack doesn't, so the message is never dead-lettered.
3. **What do you do with a message in the dead-letter queue?** Get an alert, find the cause, fix it, then publish the message to its queue again. The handler must be idempotent, because it may have run in part.
4. **Retry or dead-letter?** Retry what can pass by itself, such as a timeout, with a wait in between. Set aside what can't, such as a message that isn't valid.
5. **A quorum queue has no dead-letter queue. What happens to a poison message?** If its failures count, it is dropped once it is past the limit, 20 by default. If the consumer nacks, it goes round for ever.

## Proof in this repo
`ProofTests.Without_dead_letter_queue_one_bad_message_blocks_the_good_one` puts a bad message in front of a good one: all of the first 50 attempts go to the bad one, well past the default limit of 20, because the naive consumer nacks. `ProofTests.With_dead_letter_queue_a_bad_message_is_set_aside_and_the_good_one_gets_through` sends the same two messages: three attempts, then the good one is handled, and the bad one is in the dead-letter queue with its `MessageId` and the reason `delivery_limit`. Extra test: `With_dead_letter_queue_a_message_that_fails_once_is_retried_and_handled`. No test covers the dropped message, delayed retry, policies, at-least-once dead-lettering or a crash; those points rest on the links above. What a higher prefetch changes is reasoning, not something a test here shows.

## Learn more
- [RabbitMQ: Dead letter exchanges](https://www.rabbitmq.com/docs/dlx)
- [RabbitMQ: Poison message handling](https://www.rabbitmq.com/docs/quorum-queues#poison-message-handling)
- [RabbitMQ: reject vs nack](https://www.rabbitmq.com/docs/nack#reject-vs-nack)
- [Enterprise Integration Patterns: Dead Letter Channel](https://www.enterpriseintegrationpatterns.com/patterns/messaging/DeadLetterChannel.html)
