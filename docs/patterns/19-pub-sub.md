# 19 · Publish/Subscribe with integration events

**Category:** Integration and reliability · **Demo:** [`demos/19-pub-sub/`](../../demos/19-pub-sub/) · **Guide:** [Integration & reliability](../../PATTERN-GUIDE.md#integration--reliability)

## In one sentence
Ordering publishes an `OrderPlaced` integration event to a broker, and every service that cares subscribes with its own queue, so Ordering never knows who listens and a new subscriber needs no change in Ordering.

## The problem
Placing an order has to tell Notifications, so the customer gets a confirmation email. Written the obvious way, `PlaceOrder` takes a notification sender and calls it. Then Inventory needs to reserve stock for new orders, and later Reporting wants a feed: each one is another constructor parameter and another call in Ordering, which is redeployed for every newcomer. Ordering also waits on each of them, so a slow email server slows down placing orders.

## How it looks in .NET
- **Integration event vs domain event (#12).** A domain event stays in-process and is handled inside the same transaction as the change. An integration event crosses a process boundary through a broker, after the change is committed, and the subscribers handle it in their own transactions later ([MS e-book: integration events](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/multi-container-microservice-net-applications/integration-event-based-microservice-communications)). `OrderPlaced(MessageId, OrderId, Total)` is a plain record sent as JSON, with `MessageId` and `ContentType` in the message properties.
- **Fanout exchange, one queue per subscriber.** Ordering publishes to an exchange, never to a queue. A fanout exchange copies each message to every queue bound to it and ignores the routing key ([RabbitMQ tutorial 3](https://www.rabbitmq.com/tutorials/tutorial-three-dotnet)). Each subscriber declares a server-named, exclusive, auto-delete queue and binds it, so each gets its own copy ([Queues](https://www.rabbitmq.com/docs/queues)). A message published while no queue is bound is dropped (tutorial 3), which is why the tests start the subscribers first.
- **Code:** `RabbitMQ.Client` 7.x, async only. `PlaceOrder` (namespace `PubSub.Ordering`) calls `BasicPublishAsync`; `NotifyCustomerOnOrderPlaced` and `ReserveStockOnOrderPlaced` use an `AsyncEventingBasicConsumer` with `autoAck: false` and `BasicAckAsync`, and read the message body inside the handler, because the client may reuse its memory afterwards ([.NET client API guide](https://www.rabbitmq.com/client-libraries/dotnet-api-guide)). The `// PATTERN:` lines are the publish and each subscriber's queue binding, in [`demos/19-pub-sub/PubSub/`](../../demos/19-pub-sub/PubSub/).

```csharp
// Ordering: publish to the exchange; who listens is not its business.
var properties = new BasicProperties { MessageId = orderPlaced.MessageId.ToString(), ContentType = "application/json" };
await channel.BasicPublishAsync(exchange, routingKey: "", mandatory: false, properties, body, ct);

// Each subscriber: its own queue, bound to the same exchange.
var queue = await channel.QueueDeclareAsync(queue: "", durable: false, exclusive: true, autoDelete: true, cancellationToken: ct);
await channel.QueueBindAsync(queue.QueueName, exchange, routingKey: "", cancellationToken: ct);
consumer.ReceivedAsync += async (_, delivery) =>
{
    var orderPlaced = JsonSerializer.Deserialize<OrderPlaced>(delivery.Body.Span)!; // read the body inside the handler
    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, delivery.CancellationToken); // ack after handling
};
await channel.BasicConsumeAsync(queue.QueueName, autoAck: false, consumer, ct);
```

## Trade-offs
- **At-least-once, so duplicates.** With manual acks, a message whose consumer dies before acking is delivered again ([Consumer acknowledgements and publisher confirms](https://www.rabbitmq.com/docs/confirms)). Every handler must cope with seeing the same `MessageId` twice: the idempotent consumer, pattern #17.
- **A publish can be lost.** The demo leaves publisher confirms off, so a finished `BasicPublishAsync` doesn't mean the broker has the message (same page). Worse, a real Ordering saves the order and then publishes: a crash in between loses the event for an order that exists. Pattern #16, the outbox, closes that gap. Confirms are a per-channel option in v7 ([tutorial 7](https://www.rabbitmq.com/tutorials/tutorial-seven-dotnet)).
- **Eventual consistency and harder debugging.** Inventory reserves stock some time after the order is placed, maybe never if its handler keeps failing. A dead-letter queue ([#21](21-dead-letter-queue.md)) keeps such a message from blocking the rest until someone fixes the cause and replays it. Following one order means following messages across services; correlation IDs and tracing become essential.
- **A contract to version.** `OrderPlaced` is now a public contract: renaming a field breaks subscribers you may not know about. Add fields; don't rename or remove them.

## When NOT to use it
- The caller needs the answer now (is the card charged? is the item in stock?): that is a request/response call, made resilient (#18).
- Side effects inside one service and one database: a domain event (#12) keeps them in one transaction with no broker to run.
- One producer and one consumer that will stay that way: a plain queue is simpler. Reach for routing when subscribers want only some events: a **topic exchange** routes by pattern on the routing key ([tutorial 5](https://www.rabbitmq.com/tutorials/tutorial-five-dotnet)).

## Junior vs senior vs architect view
- **Junior:** calls each interested service from the code that placed the order. Grows out of [Observer (.NET events)](00-prerequisites.md#observer-net-events): the same idea across a process boundary.
- **Senior:** publishes integration events to an exchange, gives each subscriber its own queue, acks after handling, makes handlers idempotent (#17) and publishes through an outbox (#16). In a real app each subscriber runs in a `BackgroundService` ([Learn: hosted services](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services)); the demo starts them by hand.
- **Architect:** decides which events cross service boundaries, owns their contracts and versioning, and picks the broker and the delivery guarantees. MassTransit wraps all of this, but v9 is commercial ([v9 announcement](https://masstransit.io/introduction/v9-announcement)): a mention, not a dependency here.

## Interview questions
1. **Domain event or integration event?** Domain: in-process, same transaction, one service. Integration: across a broker, after commit, handled by other services in their own transactions.
2. **Why a queue per subscriber, not one shared queue?** Consumers on one queue compete: each message goes to one of them ([tutorial 2](https://www.rabbitmq.com/tutorials/tutorial-two-dotnet)). Pub/sub wants every subscriber to see every message, so each binds its own queue to the exchange.
3. **What does "at-least-once" mean for your handler?** The same message can arrive twice (a lost ack, a redelivery after a crash), so the handler must be idempotent, for example by recording processed `MessageId`s (#17).
4. **Can a published event be lost?** Yes: without publisher confirms you don't know the broker got it, and a crash between saving and publishing loses it entirely. The outbox (#16) saves the event in the same transaction and publishes it afterwards.
5. **Fanout or topic exchange?** Fanout sends everything to every bound queue. Topic lets each subscriber bind with a pattern such as `order.*` and get only what it needs.

## Proof in this repo
`ProofTests.Without_pub_sub_ordering_must_know_every_subscriber` runs `NaivePlaceOrder`, which takes a `NaiveNotificationSender` and calls it: Notifications records the order, the real Inventory subscriber bound to the broker hears nothing, and reflection finds `NaiveNotificationSender` among `NaivePlaceOrder`'s dependencies. `ProofTests.With_pub_sub_a_second_subscriber_needs_no_change_in_ordering` starts both subscribers on a per-test fanout exchange in a RabbitMQ Testcontainer, places one order through `PlaceOrder`, and both receive `OrderPlaced` with the same `MessageId`. The same reflection check finds no `PubSub.Notifications` or `PubSub.Inventory` type in any constructor parameter, field, property or method parameter of a `PubSub.Ordering` type.

## Learn more
- [Azure Architecture Center: Publisher-Subscriber pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/publisher-subscriber)
- [MS e-book: Integration events](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/multi-container-microservice-net-applications/integration-event-based-microservice-communications)
- [RabbitMQ .NET client API guide](https://www.rabbitmq.com/client-libraries/dotnet-api-guide)
- [RabbitMQ tutorial 3: Publish/Subscribe (.NET)](https://www.rabbitmq.com/tutorials/tutorial-three-dotnet)
