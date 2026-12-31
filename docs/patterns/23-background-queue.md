# 23 · Background queue

**Category:** Integration and reliability · **Demo:** [`demos/23-background-queue/`](../../demos/23-background-queue/) · **Guide:** [Integration & reliability](../../PATTERN-GUIDE.md#integration--reliability)

## In one sentence
A request puts slow work on a bounded in-memory queue and returns, and a hosted worker does the work, so the host knows about it and waits for the queue to empty before it stops.

## The problem
Placing an order sends a confirmation email. The email server takes seconds, so someone writes `_ = Task.Run(() => sender.SendAsync(...))` and the endpoint is fast again. Then a deploy stops the app while emails are still being sent. The host has never heard of those tasks, so it stops at once, and [background threads don't keep a process running](https://learn.microsoft.com/en-us/dotnet/standard/threading/foreground-and-background-threads). The customers get no email, and there is no error: nothing was watching the task.

## How it looks in .NET
- **The queue:** `EmailQueue` wraps `Channel.CreateBounded<Guid>(capacity)`. The bound is the first `// PATTERN:` line.
- **The worker:** `EmailWorker` is a [`BackgroundService`](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services#backgroundservice-base-class), registered with `AddHostedService<EmailWorker>()`; the queue is a singleton. `StopAsync` closes the queue and lets the base class wait for `ExecuteAsync`: the second `// PATTERN:` line.
- **It ignores `stoppingToken` on purpose.** The token fires [when the worker's `StopAsync` is called](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services#backgroundservice-base-class). A `while (!stoppingToken.IsCancellationRequested)` loop leaves the queued emails behind, and passing the token to the send cancels them. The [queue sample on Learn](https://learn.microsoft.com/en-us/dotnet/core/extensions/queue-service) does both, which suits work that may be dropped.

```csharp
protected override async Task ExecuteAsync(CancellationToken stoppingToken)
{
    await foreach (var orderId in queue.ReadAllAsync()) // ends when the queue is completed and empty
    {
        try { await sender.SendAsync(orderId, CancellationToken.None); }
        catch (Exception ex) { logger.LogError(ex, "The confirmation email for order {OrderId} was not sent.", orderId); }
    }
}

public override Task StopAsync(CancellationToken cancellationToken)
{
    queue.Complete();
    return base.StopAsync(cancellationToken);
}
```

## Trade-offs
- **The queue lives in memory.** A normal stop empties it; a crash loses it. Work that must survive goes in a table in the same transaction as the order (#16) or to a broker (#19), at the cost of a relay or a server to run.
- **The host waits, but not for ever.** The [shutdown timeout is 30 seconds by default](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services#stopasync). A drain that takes longer [ends ungracefully at the timeout](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services#backgroundservice-base-class), and the rest is lost. So (capacity + 1) × time per email, counting the one being sent, should fit in it; if not, raise [`HostOptions.ShutdownTimeout`](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.hosting.hostoptions.shutdowntimeout). The platform has its own limit: `docker stop` kills a Linux container [after 10 seconds by default](https://docs.docker.com/reference/cli/docker/container/stop/). And because no token stops a send that hangs, the sender needs its own timeout (#18).
- **Bounded or unbounded.** Unbounded never makes the caller wait, but memory grows for as long as orders come in faster than emails go out. When a bounded queue is full, [the default is to wait](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels#full-mode-behavior); the other modes drop the newest item, the oldest or the one being written. Waiting suits emails, and dropping suits data that is soon out of date, such as stock levels for a dashboard.
- **One bad email.** An exception that leaves `ExecuteAsync` [stops the host by default](https://learn.microsoft.com/en-us/dotnet/core/compatibility/core-libraries/6.0/hosting-exception-handling), hence the `try`/`catch` per email. From .NET 11, `RunAsync` and `StopAsync` [then throw](https://learn.microsoft.com/en-us/dotnet/core/compatibility/extensions/11/ihost-runasync-stopasync-throw-backgroundservice-failure), so the app typically exits with a failure code. On .NET 10 LTS they complete normally, which usually means exit code 0, and whoever watches the exit code sees nothing wrong.
- **Orders during the shutdown.** Once the queue is closed, `EnqueueAsync` throws [`ChannelClosedException`](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels#bounding-strategies). An order saved just before that has no email: one more reason for #16 when the email matters.

## When NOT to use it
- The work must not be lost, such as charging a card: use an outbox (#16) or a broker (#19).
- The caller needs the result: `await` the work in the request.
- The work runs on a schedule, or needs stored retries and a dashboard: Hangfire keeps jobs in [persistent storage](https://docs.hangfire.io/en/latest/), and Quartz.NET [can keep them in a database](https://www.quartz-scheduler.net/docs/4.x/stores/).

## Junior vs senior vs architect view
- **Junior:** writes `_ = Task.Run(...)` and sees a fast endpoint. The worker grows out of [Template Method](00-prerequisites.md#template-method): `BackgroundService` owns start and stop, and you fill in `ExecuteAsync`.
- **Senior:** gives the work an owner, bounds the queue, decides what happens at shutdown and after a failure, and creates [a scope per item](https://learn.microsoft.com/en-us/dotnet/core/extensions/scoped-service) when the worker needs a `DbContext`, because a hosted service is a singleton (#1).
- **Architect:** sees [queue-based load leveling](https://learn.microsoft.com/en-us/azure/architecture/patterns/queue-based-load-leveling) inside one process, and moves the queue out to a broker when the work must survive a crash or be shared by several instances.

## Interview questions
1. **What is wrong with `_ = Task.Run(...)` in a request?** Nobody owns the task. The host doesn't wait for it at shutdown, no code handles its exception, and nothing limits how many run at once.
2. **Why does your worker ignore `stoppingToken`?** It fires when the host stops the worker, just when the queued emails must go out. The worker stops when the queue is completed and empty, and the shutdown timeout is the limit.
3. **What happens to the queue in a crash?** It is gone. If that isn't acceptable, the work belongs in a table or a broker.
4. **Why a bounded queue?** An unbounded one hides a slow email server until memory runs out. A bound makes the caller wait, or drops items if you choose that.
5. **What happens when `ExecuteAsync` throws?** By default the host logs it and stops. From .NET 11, `RunAsync` throws as well. Catch per item, so that one failure costs one email.

## Proof in this repo
`ProofTests.Without_background_queue_unsent_emails_are_lost_at_shutdown` holds the sender, places three orders with `NaivePlaceOrder` and stops the host: it stops, and nothing was sent. `ProofTests.With_background_queue_shutdown_waits_until_every_email_is_sent` does the same with the queue: `StopAsync` finishes only after the sender is released, and by then all three emails were sent in order. Two extra tests: `With_background_queue_a_full_queue_makes_the_caller_wait` (capacity 1) and `With_background_queue_one_failed_email_does_not_stop_the_rest`. No test covers the shutdown timeout, the drop modes, a crash or an escaping exception; those points rest on the links above.

## Learn more
- [MS Docs: Hosted services](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services)
- [MS Docs: Channels](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels)
- [Azure: Queue-Based Load Leveling](https://learn.microsoft.com/en-us/azure/architecture/patterns/queue-based-load-leveling)
