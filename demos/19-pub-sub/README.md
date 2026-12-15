# 19 · Pub/Sub

Shows Ordering publishing `OrderPlaced` to a RabbitMQ fanout exchange that Notifications and Inventory each subscribe to with their own queue. Both get the same message, and no Ordering type mentions either subscriber; the naive version calls Notifications directly, so Inventory hears nothing until Ordering is edited.

Prerequisite: Docker Desktop (Linux containers) running. Run: `dotnet test --project demos/19-pub-sub/PubSub.Tests`

[Pattern note](../../docs/patterns/19-pub-sub.md) · [Guide row](../../PATTERN-GUIDE.md#integration--reliability) · [Proof test](PubSub.Tests/ProofTests.cs)
