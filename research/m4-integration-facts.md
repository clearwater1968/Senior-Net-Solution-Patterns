# What .NET 11, HybridCache, Http.Resilience, RabbitMQ.Client and Testcontainers facts do the M4 demos depend on? (checked 2026-12-15)

Research for [#87](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/87), a child of the M4 map [#93](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/93). The owner's decisions are already in the hand-off spec [#94](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/94). This note fills the rows #94 leaves open: the `RabbitMQ.Client` and `Testcontainers.RabbitMq` versions, the RabbitMQ image tag, and the facts behind pattern #19 Pub/Sub. It also confirms the pattern #20 and pattern #18 package facts, gives the `SKIP LOCKED` fact for the pattern #16 note, and checks the brief for anything dead.

**How it was checked.** Each claim cites a primary source: the NuGet registration API, the `rabbitmq/rabbitmq-dotnet-client` source, release notes and `PublicAPI.Shipped.net8.0.txt` at tag `v7.3.1`, rabbitmq.com, the `rabbitmq/rabbitmq-tutorials` repo, the Testcontainers for .NET source at tag `4.17.0`, the Docker official-images definition and Docker Hub, the PostgreSQL docs, Microsoft Learn, GitHub Docs and the `actions/runner-images` readme. I also ran a throwaway xUnit v3 test project outside the repo. It used the **installed SDK 11.0.100** and the repo's settings: `net11.0`, `Nullable`, `TreatWarningsAsErrors`, and the MTP runner from `global.json`. The packages were `xunit.v3` 4.0.3, `RabbitMQ.Client` 7.3.1 and `Testcontainers.RabbitMq` 4.17.0, run against `rabbitmq:4.4-alpine` on Docker Desktop 29.9.2 (Linux engine, 12 CPUs, 7.6 GiB for Docker). It built with 0 warnings and the test passed on every run. Rows marked **Observed** come from those runs.

## 1. `RabbitMQ.Client` version and target frameworks

| Package | Version | Published | Targets / dependencies | Source |
|---|---|---|---|---|
| `RabbitMQ.Client` | **7.3.1** | 2026-12-15 (GitHub release 08:42 UTC, NuGet 09:06 UTC) | `net8.0` and `netstandard2.0` only; on `net8.0` it depends on `System.Diagnostics.DiagnosticSource >= 9.0.4`, `System.IO.Pipelines >= 8.0.0`, `System.Threading.RateLimiting >= 8.0.0`. Not deprecated. | [NuGet](https://www.nuget.org/packages/RabbitMQ.Client/7.3.1), [`RabbitMQ.Client.csproj` at v7.3.1](https://github.com/rabbitmq/rabbitmq-dotnet-client/blob/v7.3.1/projects/RabbitMQ.Client/RabbitMQ.Client.csproj), [release v7.3.1](https://github.com/rabbitmq/rabbitmq-dotnet-client/releases/tag/v7.3.1) |
| `RabbitMQ.Client` | 7.3.0 | 2026-11-23 | Same targets. | [release v7.3.0](https://github.com/rabbitmq/rabbitmq-dotnet-client/releases/tag/v7.3.0) |

- **It runs on net11.0** through its `net8.0` asset. There is no `net10.0` or `net11.0` build. **Observed:** it built clean under `TreatWarningsAsErrors` and ran on runtime 11.0.0.
- **Only 7.3.x is supported.** The 7.3.0 release notes say "With this release, `7.2.x` and `6.x` are end of life", with no further releases, security fixes included. 7.3.0 shipped two security fixes: `amqps://` URIs now verify the broker's host name (GHSA-7xr9-fg47-hh5x), and deeply nested field tables are rejected (GHSA-qhmm-xgrg-q669). Source: [release v7.3.0](https://github.com/rabbitmq/rabbitmq-dotnet-client/releases/tag/v7.3.0).
- **7.3.1 is a bug-fix release.** It covers null-argument checks in `BasicPublishAsync`, large-message publishing, endpoint cloning and recovery bookkeeping, with no API removals. Source: [release v7.3.1](https://github.com/rabbitmq/rabbitmq-dotnet-client/releases/tag/v7.3.1). It was published on the day of this check. 7.3.0 is the fallback if a three-week-old release is preferred. Both carry the security fixes.
- **7.3.0 changes that touch a warnings-as-errors build** (same release notes):
  - `IChannel` gained four abstract `BasicPublishAsync` overloads, so a hand-written `IChannel` test double no longer compiles. Pattern #19 doesn't implement `IChannel`.
  - `Headers.XQueueMode` is `[Obsolete]`, because RabbitMQ 4.3 removed classic queue v1.
  - `RabbitMQActivitySource.ContextInjector`, `ContextExtractor`, `UseRoutingKeyAsOperationName` and `TracingOptions` are `[Obsolete]`.

  The pattern #19 demo uses none of these.
- The Testcontainers repo's own RabbitMQ tests pin `RabbitMQ.Client` 7.2.2 at tag 4.17.0 ([`Directory.Packages.props`](https://github.com/testcontainers/testcontainers-dotnet/blob/4.17.0/Directory.Packages.props)). The two packages don't depend on each other, so there's no version coupling. **Observed:** 7.3.1 and 4.17.0 together restore and build with no warning.

## 2. The v7 async API that pattern #19 uses

The signatures below are copied from [`PublicAPI.Shipped.net8.0.txt` at v7.3.1](https://github.com/rabbitmq/rabbitmq-dotnet-client/blob/v7.3.1/projects/RabbitMQ.Client/PublicAPI/PublicAPI.Shipped.net8.0.txt), the client's public-API approval file. Usage matches the [.NET API guide](https://www.rabbitmq.com/client-libraries/dotnet-api-guide). Every row was **Observed** in the probe unless it says otherwise.

| Step | v7 API (namespace `RabbitMQ.Client`) | Notes |
|---|---|---|
| Connect | `new ConnectionFactory { Uri = new Uri(container.GetConnectionString()) }`, then `await factory.CreateConnectionAsync(ct)` returns `Task<IConnection>` | `IConnection : IAsyncDisposable`, so `await using` works. If the broker is unreachable, `CreateConnectionAsync` throws `BrokerUnreachableException` ([v7-MIGRATION.md](https://github.com/rabbitmq/rabbitmq-dotnet-client/blob/v7.3.1/v7-MIGRATION.md)). |
| Channel | `await connection.CreateChannelAsync(CreateChannelOptions? options = null, ct)` returns `Task<IChannel>` | `IChannel : IAsyncDisposable`. v6's `IModel` / `CreateModel()` is gone ("`IModel` has been renamed to `IChannel`", v7-MIGRATION.md). |
| Exchange | `await channel.ExchangeDeclareAsync(exchange, ExchangeType.Fanout, cancellationToken: ct)` | The extension overload defaults to `durable = false, autoDelete = false`. `ExchangeType.Fanout` is `"fanout"`. A per-test exchange stays in the broker until the container goes; `autoDelete: true` would remove it once its last queue unbinds. Both are harmless here. |
| Queue | `await channel.QueueDeclareAsync(queue: "", durable: false, exclusive: true, autoDelete: true, cancellationToken: ct)` returns `QueueDeclareOk`; the name is `.QueueName` | The extension's **defaults are already** `queue = "", durable = false, exclusive = true, autoDelete = true`, so a bare `QueueDeclareAsync()` gives a server-named, exclusive, auto-delete queue. Name shape: `amq.gen-…`. |
| Bind | `await channel.QueueBindAsync(queue, exchange, routingKey: "", cancellationToken: ct)` | A fanout exchange ignores the routing key. |
| Publish | `await channel.BasicPublishAsync(exchange, routingKey: "", mandatory: false, basicProperties: props, body: bytes, cancellationToken: ct)` returns `ValueTask` | **`mandatory` is required whenever you pass properties.** The overloads that take `basicProperties` are `BasicPublishAsync<TProperties>(exchange, routingKey, bool mandatory, TProperties basicProperties, ReadOnlyMemory<byte> body, …)` (`where TProperties : IReadOnlyBasicProperties, IAmqpHeader`). Only the `PublicationAddress` overload skips it. |
| Properties | `new BasicProperties { MessageId = id.ToString(), ContentType = "application/json" }` | `MessageId` and `ContentType` are `string`. v6's `channel.CreateBasicProperties()` is gone: "Just create a new instance of the `BasicProperties` class" (v7-MIGRATION.md). The consumer reads `ea.BasicProperties.MessageId` / `.ContentType` from `IReadOnlyBasicProperties`. |
| Consumer | `var consumer = new AsyncEventingBasicConsumer(channel); consumer.ReceivedAsync += async (sender, ea) => { … };` | **The event is `ReceivedAsync`** (v6: `Received`). The handler is `AsyncEventHandler<BasicDeliverEventArgs>`, which is `delegate Task (object sender, TEvent @event)` ([`AsyncEventHandler.cs`](https://github.com/rabbitmq/rabbitmq-dotnet-client/blob/v7.3.1/projects/RabbitMQ.Client/Events/AsyncEventHandler.cs), [`AsyncEventingBasicConsumer.cs`](https://github.com/rabbitmq/rabbitmq-dotnet-client/blob/v7.3.1/projects/RabbitMQ.Client/Events/AsyncEventingBasicConsumer.cs)). Also exposes `RegisteredAsync`, `UnregisteredAsync`, `ShutdownAsync`. |
| Body | `ea.Body` is `ReadOnlyMemory<byte>`, owned by the client | Deserialize or copy **inside** the handler: the memory "can be deallocated at any moment after the handler returns" ([API guide](https://www.rabbitmq.com/client-libraries/dotnet-api-guide); v7-MIGRATION.md). `JsonSerializer.Deserialize<OrderPlaced>(ea.Body.Span)` inside the handler works. |
| Consume | `await channel.BasicConsumeAsync(queue, autoAck: false, consumer, ct)` returns `Task<string>` (consumer tag) | Extension overload on `IChannelExtensions`. |
| Ack | `await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, ct)` returns `ValueTask` | Called on the subscriber's own channel. |

**Gone since v6** (none of these appear in the v7.3.1 public API file): `IModel`, `CreateModel`, `CreateBasicProperties`, `ConfirmSelect`, `WaitForConfirms*`, the synchronous `EventingBasicConsumer`, `ConnectionFactory.DispatchConsumersAsync`, and `AsyncEventingBasicConsumer.Received`. 7.0.0 shipped on 2024-11-06 ([release v7.0.0](https://github.com/rabbitmq/rabbitmq-dotnet-client/releases/tag/v7.0.0)); posts older than that show v6 code, which doesn't compile against 7.x. Also from v7-MIGRATION.md: a `ContinuationTimeout` now surfaces as `OperationCanceledException`, not `TimeoutException`.

**Publisher confirms (note only; the demo leaves them off).** In v7 they are per-channel options passed when the channel is created. There is no `ConfirmSelect` call:

```csharp
var options = new CreateChannelOptions(
    publisherConfirmationsEnabled: true,
    publisherConfirmationTrackingEnabled: true);
await using var channel = await connection.CreateChannelAsync(options);
await channel.BasicPublishAsync(exchange, "", mandatory: true, basicProperties: props, body: bytes);
// with tracking on, the await completes only when the broker confirms; a nack or return throws PublishException
```

- **Constructor:** `CreateChannelOptions(bool publisherConfirmationsEnabled, bool publisherConfirmationTrackingEnabled, RateLimiter? outstandingPublisherConfirmationsRateLimiter = null, ushort? consumerDispatchConcurrency = 1)`. Source: public API file.
- **Where to enable them:** "Publisher confirms are enabled at the channel level via the `CreateChannelOptions` class", and "These options must be passed to every channel that will use publisher confirms". Source: [tutorial 7 (.NET)](https://www.rabbitmq.com/tutorials/tutorial-seven-dotnet). The tutorial's code uses exactly the two named arguments above ([`PublisherConfirms.cs`](https://github.com/rabbitmq/rabbitmq-tutorials/blob/main/dotnet/PublisherConfirms/PublisherConfirms.cs), built against `RabbitMQ.Client` 7.2.1).
- **What a nack or return throws:** `PublishException` (it has `IsReturn` and `PublishSequenceNumber`), set on the publish task in [`Channel.PublisherConfirms.cs` at v7.3.1](https://github.com/rabbitmq/rabbitmq-dotnet-client/blob/v7.3.1/projects/RabbitMQ.Client/Impl/Channel.PublisherConfirms.cs). Not observed: the probe ran without confirms.
- **Why the demo leaves them off:** without confirms, a completed `BasicPublishAsync` means only that the frame was written, not that the broker accepted the message. That is the gap the pattern #16 note picks up.

## 3. `Testcontainers.RabbitMq`

| Package | Version | Published | Targets | Source |
|---|---|---|---|---|
| `Testcontainers.RabbitMq` | **4.17.0** | 2026-11-16 (same day as `Testcontainers.PostgreSql` 4.17.0) | `netstandard2.0/2.1`, `net8.0`, `net9.0`, `net10.0`; depends on `Testcontainers >= 4.17.0`. Not deprecated. 4.17.0 is the latest release. | [NuGet](https://www.nuget.org/packages/Testcontainers.RabbitMq/4.17.0), [GitHub releases](https://github.com/testcontainers/testcontainers-dotnet/releases) |

Builder API at tag 4.17.0 ([`RabbitMqBuilder.cs`](https://github.com/testcontainers/testcontainers-dotnet/blob/4.17.0/src/Testcontainers.RabbitMq/RabbitMqBuilder.cs), [`RabbitMqContainer.cs`](https://github.com/testcontainers/testcontainers-dotnet/blob/4.17.0/src/Testcontainers.RabbitMq/RabbitMqContainer.cs)):

- **Pass the image to the constructor:** `new RabbitMqBuilder("rabbitmq:4.4-alpine").Build()`. There is also an `IImage` overload.
- **The parameterless constructor and the `RabbitMqImage` constant (`"rabbitmq:3.11"`) are `[Obsolete]`.** That is the same trap as `PostgreSqlBuilder` in M3. **Observed:** `new RabbitMqBuilder()` fails the build with `error CS0618: 'RabbitMqBuilder.RabbitMqBuilder()' is obsolete`. The old default image `rabbitmq:3.11` belongs to a series that is end of life (section 4).
- **Connection string:** `container.GetConnectionString()` returns an AMQP URI, `amqp://rabbitmq:rabbitmq@<host>:<mapped port>/`, built from the username, the password and the mapped port 5672. Feed it to `ConnectionFactory.Uri`. That is how the module's own test does it ([`RabbitMqContainerTest.cs` at 4.17.0](https://github.com/testcontainers/testcontainers-dotnet/blob/4.17.0/tests/Testcontainers.RabbitMq.Tests/RabbitMqContainerTest.cs)).
- **Defaults:** port 5672, user and password `rabbitmq`/`rabbitmq` (`WithUsername` / `WithPassword` change them), and a wait strategy that waits until the log says `Server startup complete`. Source: [`RabbitMqBuilder.Generated.md`](https://github.com/testcontainers/testcontainers-dotnet/blob/4.17.0/src/Testcontainers.RabbitMq/RabbitMqBuilder.Generated.md), [module docs](https://dotnet.testcontainers.org/modules/rabbitmq/). **Observed:** that log line still marks readiness on RabbitMQ 4.4.2.
- **Docker not running:** the fixture can catch `DockerUnavailableException` (namespace `DotNet.Testcontainers.Builders`) exactly as M3's `PostgresFixture` does. That shape compiled in the probe. The throw itself was not exercised: Docker was running. M3 established the behaviour.

## 4. The RabbitMQ image tag

| Series | Latest patch | Community support ends | Source |
|---|---|---|---|
| **4.4** | **4.4.2** (GitHub release 2026-12-14; rabbitmq.com's table still says 4.4.1) | 2027-07-31 | [release information](https://www.rabbitmq.com/release-information), [server release v4.4.2](https://github.com/rabbitmq/rabbitmq-server/releases/tag/v4.4.2) |
| 4.3 | 4.3.9 | 2027-01-31 | same |
| 4.2 and older | | Community support over (4.2 ended 2026-07-31; 3.x long gone) | same |

Docker Hub official tags, from the [official-images definition](https://github.com/docker-library/official-images/blob/master/library/rabbitmq) (last updated 2026-12-14) and the [Docker Hub tags](https://hub.docker.com/_/rabbitmq/tags) API:

| Tag | Aliases | amd64 compressed | Fit |
|---|---|---|---|
| **`rabbitmq:4.4-alpine`** | `4.4.2-alpine`, `4-alpine`, `alpine` | ≈ 90.6 MB (283 MB on disk, **Observed**) | **Recommended.** Smallest image for the current series. |
| `rabbitmq:4.4-management-alpine` | `4.4.2-management-alpine` | ≈ 95.0 MB | Adds the management plugin and web UI, which no test uses. |
| `rabbitmq:4.4` (Ubuntu) | `4.4.2`, `4`, `latest` | ≈ 134.3 MB | Larger. |

**Recommendation: pin `rabbitmq:4.4-alpine`.** This matches the repo's `postgres:18-alpine` convention: the series is pinned, patches float. Use `rabbitmq:4.4.2-alpine` only if a fully frozen image is wanted. **Observed:** the image reports `RABBITMQ_VERSION=4.4.2` and logs `Starting RabbitMQ 4.4.2 on Erlang 29.2`.

**Server-side deprecations checked against the pattern #19 topology.** RabbitMQ deprecates "transient non-exclusive queues", which it describes as queues "both non-durable and non-exclusive", and points to "durable queues or exclusive transient queues" instead. Since 4.3.0 such queues can't be declared by default. The demo's queues are **exclusive**, so they aren't affected. No deprecation covers non-durable exchanges. Sources: [deprecated features list](https://www.rabbitmq.com/release-information/deprecated-features-list), [Queues](https://www.rabbitmq.com/docs/queues).

## 5. Observed run: start time, memory, delivery

The probe test does what pattern #19's `With_` test will do:

1. A class fixture `RabbitMqFixture : IAsyncLifetime` starts one container with `new RabbitMqBuilder("rabbitmq:4.4-alpine")` and exposes `CreateConnectionAsync()`.
2. The test opens one connection, a publisher channel and a fanout exchange `order-placed-{guid}`.
3. Two subscribers, each on its own channel, bind an exclusive, auto-delete, server-named queue and attach an `AsyncEventingBasicConsumer` with `autoAck: false` and `BasicAckAsync`.
4. The test publishes one `OrderPlaced` as JSON with `MessageId` and `ContentType` set and no confirms. It awaits both `TaskCompletionSource<…>(RunContinuationsAsynchronously)` with `WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)`.

| Measurement | Value | Notes |
|---|---|---|
| Container start, **first run** (image pull included) | 34.3 s | `StartAsync()` timed in the fixture; Docker Desktop, home connection. |
| Container start, **warm** (image cached) | 15.5 s, 15.5 s, 15.5 s | Three runs. RabbitMQ itself logs "Time to start RabbitMQ: 13393 ms". A plain `docker run` took 16.6 s to `Server startup complete`, so nearly all of this is the broker's own boot, not Testcontainers. |
| Container start while the repo's three Postgres demos ran their tests at the same time | 28.0 s; 51.6 s on a run with a heavier `docker stats` sampler | CPU contention on the laptop. Expect the pattern #19 test run to take about 20–30 s on CI, mostly broker boot. |
| Publish to **both** deliveries | 85–146 ms | Well inside the 5 s `WaitAsync` budget. |
| RabbitMQ container memory, idle after the test | 107–122 MiB | `docker stats --no-stream` |
| Ryuk container | ≈ 10 MiB each | **One per test process.** With four test projects running, there were four Ryuks. |
| Peak while running alongside the solution's tests | **8 containers, ≈ 290 MiB in total**: 1 RabbitMQ (≈ 117 MiB), 3 Postgres (≈ 38–80 MiB each), 4 Ryuk | `dotnet test --solution SeniorNetPatterns.slnx -c Release --no-build` (41 tests, all passed) and the probe started at the same moment. |
| Queue name | `amq.gen-…` | Server-named. |
| Headers received | `MessageId` equal to the record's `MessageId`; `ContentType` `application/json` | Asserted. |

## 6. CI: one `dotnet test`, containers in parallel, on `ubuntu-24.04`

- **One `dotnet test` over the solution.** [`ci.yml`](../.github/workflows/ci.yml) runs `dotnet build -c Release`, then `dotnet test --solution SeniorNetPatterns.slnx -c Release --no-build` on `ubuntu-24.04`. There is no service container, no Docker setup step and no caching (read, not edited).
- **Test projects run in parallel, so the containers start together.** In MTP mode, `--max-parallel-test-modules` "Specifies the maximum number of test modules that can run in parallel. The default is `Environment.ProcessorCount`" ([Learn: dotnet test with MTP](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-mtp)). With four CPUs on the runner, up to four test projects run at once. The Postgres demos (pattern #6, pattern #13 and pattern #15 today; pattern #16 and pattern #17 later) and pattern #19's RabbitMQ can therefore all be starting containers at the same moment, each project with its own Ryuk. **Observed** locally with three Postgres demos and the probe: all passed, peak about 290 MiB.
- **The runner provides Docker with no extra setup.** The `ubuntu-24.04` image (version 20261129.29.1) ships **Docker Client and Server 28.0.4**, Compose 2.38.2, Buildx 0.39.1 and **.NET SDK 11.0.100** ([runner-images: Ubuntu2404-Readme.md](https://github.com/actions/runner-images/blob/main/images/ubuntu/Ubuntu2404-Readme.md)). Testcontainers says CI needs only Docker installed ([Testcontainers: CI](https://dotnet.testcontainers.org/cicd/)); M3's three Postgres demos already run green on it (CI on `main` at a21b440 succeeded on 2026-12-15).
- **Runner size.** The repo is **public**, so the standard `ubuntu-24.04` runner has **4 CPUs, 16 GB RAM and 14 GB SSD** (private repos get 2 CPUs and 8 GB) ([GitHub Docs: GitHub-hosted runners](https://docs.github.com/en/actions/reference/runners/github-hosted-runners)). About 0.3 GB of containers is far below that. Each run pulls `rabbitmq:4.4-alpine` (≈ 91 MB compressed) and `postgres:18-alpine` fresh.
- **Answer: yes.** Postgres and RabbitMQ containers in one test run need no CI change. **Not verified here:** an actual run on GitHub. The pattern #19 PR's own CI run is the check, as #94 already requires.

## 7. Postgres `FOR UPDATE SKIP LOCKED` (pattern #16 note only)

- **What it does.** "With `SKIP LOCKED`, any selected rows that cannot be immediately locked are skipped. Skipping locked rows provides an inconsistent view of the data, so this is not suitable for general purpose work, but can be used to avoid lock contention with multiple consumers accessing a queue-like table." Source: [PostgreSQL 18: SELECT, The Locking Clause](https://www.postgresql.org/docs/18/sql-select.html); the text is the same in the [current docs (19)](https://www.postgresql.org/docs/current/sql-select.html). An outbox table read by several relays is exactly that queue-like table.
- **Locks last until the transaction ends.** "Row-level locks are released at transaction end or during savepoint rollback" ([PostgreSQL 18: Explicit Locking, 13.3.2](https://www.postgresql.org/docs/18/explicit-locking.html)). So the relay must read, publish and set `ProcessedAt` **inside one explicit transaction**. Outside a transaction, each statement autocommits and the lock is gone at once.
- **Two more facts from the same SELECT page:**
  - "If a `LIMIT` is used, locking stops once enough rows have been returned to satisfy the limit". So `ORDER BY "OccurredAt" LIMIT n FOR UPDATE SKIP LOCKED` locks one batch.
  - At `READ COMMITTED`, `ORDER BY` with a locking clause can return rows out of order.
- **EF Core 11 has no LINQ operator for it.** dotnet/efcore [#26042](https://github.com/dotnet/efcore/issues/26042), "Support SELECT FOR UPDATE / UPDLOCK (pessimistic concurrency)", is still **open, in the Backlog milestone, labelled `needs-design`** (checked 2026-12-15). The Npgsql provider v11.0.0 source has no locking operator either. A code search for `ForUpdate` in `npgsql/efcore.pg` hits only bulk-update tests.
- **How to express it: raw SQL through `FromSql` on the `DbSet`, inside `Database.BeginTransactionAsync()`:**

  ```csharp
  await using var tx = await db.Database.BeginTransactionAsync(ct);
  var batch = await db.OutboxMessages
      .FromSql($"""
          SELECT * FROM "OutboxMessages"
          WHERE "ProcessedAt" IS NULL
          ORDER BY "OccurredAt"
          LIMIT {batchSize}
          FOR UPDATE SKIP LOCKED
          """)
      .ToListAsync(ct);
  // publish each, set ProcessedAt, SaveChangesAsync, then tx.CommitAsync
  ```

  - **Parameters:** `FromSql` takes an interpolated string and sends each value as a `DbParameter` ([Learn: SQL Queries](https://learn.microsoft.com/en-us/ef/core/querying/sql-queries)).
  - **Don't compose over it:** with LINQ operators on top, EF "will treat your SQL as a subquery and compose over it". Keep `ORDER BY`/`LIMIT` in the SQL and call `ToListAsync` directly, so the locking clause stays on the outer query (same page).
  - **Tracking:** results are tracked like any entity query, so setting `ProcessedAt` and calling `SaveChangesAsync` works (same page).
  - **Not observed:** this snippet was not run; pattern #16 keeps a single relay and mentions `SKIP LOCKED` in the note only, per #94.

## 8. Moot for M4 (per #94)

- **Hosting / `BackgroundService` start and stop:** moot. No M4 demo hosts a `BackgroundService`. Pattern #16's tests call `OutboxRelay.PublishPendingAsync` directly, and a "restart" is a new relay with a new `DbContext`.
- **`FakeTimeProvider` / `Microsoft.Extensions.TimeProvider.Testing`:** moot. No M4 test controls time; pattern #18 uses `Retry.Delay = TimeSpan.Zero`.

## 9. HybridCache and Http.Resilience (pattern #20 and pattern #18, already built)

| Package | Version | Published | Targets | Source |
|---|---|---|---|---|
| `Microsoft.Extensions.Caching.Hybrid` | **11.1.0**, latest stable | 2026-12-08 | includes `net11.0`; not deprecated | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Caching.Hybrid/11.1.0) |
| `Microsoft.Extensions.Http.Resilience` | **11.1.0**, latest stable | 2026-12-08 | includes `net11.0`; via `Microsoft.Extensions.Resilience` 11.1.0 it depends on `Polly.Extensions` / `Polly.RateLimiting >= 8.7.0` (Polly v8); not deprecated | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Http.Resilience/11.1.0), [Microsoft.Extensions.Resilience 11.1.0](https://www.nuget.org/packages/Microsoft.Extensions.Resilience/11.1.0) |

Both versions match `Directory.Packages.props`.

- **Stampede protection, the quote the pattern #20 note uses:** "A `HybridCache` instance ensures that only one concurrent caller for a given key calls the factory method, and all other callers using the same instance wait for the result of that call." The page adds: "This coordination doesn't extend to other `HybridCache` instances". Source: [Learn: HybridCache library in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/hybrid?view=aspnetcore-11.0) (updated 2026-12-03).
- **`RemoveAsync` and `RemoveByTagAsync`** (same page):
  - `RemoveAsync` removes the entry from both the primary and the secondary cache.
  - `RemoveByTagAsync` is a "logical operation, not a physical deletion": entries created before the invalidation are treated as misses.
- **Standard-handler defaults, matching what #94 quotes**, from the table on [Learn: Build resilient HTTP apps](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience):
  - rate limiter: queue 0, permit 1,000;
  - total timeout: 30 s;
  - retry: 3 retries, exponential backoff, jitter, 2 s delay;
  - circuit breaker: failure ratio 10 %, minimum throughput 100, sampling 30 s, break 5 s;
  - attempt timeout: 10 s.
- **What retry and the circuit breaker handle** (same page): HTTP 500 and above, 408, 429, `HttpRequestException` and `TimeoutRejectedException`.
- **POST is retried by default** (same page): "By default, the standard resilience handler is configured to make retries for all HTTP methods". `DisableForUnsafeHttpMethods()` turns that off for POST, PATCH, PUT, DELETE and CONNECT.

## 10. Dead, deprecated or renamed things the brief names for patterns 16 to 20

| Named in | Item | Status (2026-12-15) | Source |
|---|---|---|---|
| Brief 6, Messaging | RabbitMQ "official client" | Alive, **7.3.1**. **6.x and 7.2.x are end of life** since 7.3.0. The v7 API is async-only with renamed types (section 2), so v6-era samples don't compile. | Section 1 |
| Brief 6, Messaging | RabbitMQ in Docker | Alive. Use 4.4 (community support to 2027-07-31). Testcontainers' obsolete default `rabbitmq:3.11` is out of community support. | Section 4 |
| Brief 6, Messaging | "MassTransit v9 is commercial" | Still true. The [v9 announcement](https://masstransit.io/introduction/v9-announcement) moves v9 to a commercial licence with v8 kept open source. [`MassTransit` 9.3.0](https://www.nuget.org/packages/MassTransit/9.3.0) (2026-11-18) points its licence to massient.com. Note mention only. | linked |
| Brief 6, Resilience | `Microsoft.Extensions.Http.Resilience` (Polly v8) | Alive, 11.1.0, on Polly 8.x. | Section 9 |
| Brief 6, Resilience | "`Microsoft.Extensions.Http.Polly` is deprecated" | Learn says so: "The Microsoft.Extensions.Http.Polly NuGet package is deprecated" ([Learn: resilience overview](https://learn.microsoft.com/en-us/dotnet/core/resilience/)). **But NuGet still ships it with no deprecation flag:** 11.0.1, 2026-12-08, `deprecation: null`. The brief's wording holds per Microsoft's docs. A note that says "deprecated" should link Learn, not NuGet. | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Http.Polly/11.0.1) |
| Brief 6, Caching | `HybridCache`, in-memory only | Alive, 11.1.0. | Section 9 |
| Brief 6, Local run / Tests | Testcontainers | Alive, 4.17.0. The parameterless `RabbitMqBuilder` is obsolete and breaks the build, like `PostgreSqlBuilder` in M3. | Section 3 |
| Brief 6, Fake external services | "switchable fault injection (delays, 500s, timeouts)" | Not a deprecation: #94 dropped delays and timeouts from pattern #18 on purpose. | #94 |
| Brief 8, pattern #16 / pattern #17 | Postgres, `SKIP LOCKED` (via #94) | Alive. Still no EF LINQ operator; use `FromSql`. | Section 7 |

Nothing named for patterns 16 to 20 is dead or renamed. The renames are inside the RabbitMQ client API (section 2), which the brief doesn't spell out. No ADR is needed.

## Recommendations for the pattern #19 issue

- **Packages** (add to `Directory.Packages.props` in the pattern #19 PR):

  ```xml
  <PackageVersion Include="RabbitMQ.Client" Version="7.3.1" />
  <PackageVersion Include="Testcontainers.RabbitMq" Version="4.17.0" />
  ```

  `RabbitMQ.Client` goes in the `PubSub` project. `Testcontainers.RabbitMq` goes in `PubSub.Tests`, which gets `RabbitMQ.Client` through its project reference.
- **Image:** `new RabbitMqBuilder("rabbitmq:4.4-alpine").Build()`. Never use the parameterless builder: it fails the build.
- **Fixture:** `CreateConnectionAsync()` returns `new ConnectionFactory { Uri = new Uri(_container.GetConnectionString()) }.CreateConnectionAsync()`. Catch `DockerUnavailableException` as M3's fixture does.
- **API names for the issue text:**
  - `AsyncEventingBasicConsumer.ReceivedAsync`, not `Received`;
  - `BasicPublishAsync(exchange, "", mandatory: false, basicProperties: props, body: bytes)`: `mandatory` must be passed alongside properties;
  - `QueueDeclareAsync()` with its defaults gives the server-named, exclusive, auto-delete queue;
  - deserialize `ea.Body` inside the handler.
- **Note facts:** publisher confirms use `new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true)`, and a nack or return throws `PublishException`.
- **Expect:** about 15 s of broker boot per test run locally, longer while other container demos start alongside; about 120 MiB per RabbitMQ container. No `ci.yml` change.
