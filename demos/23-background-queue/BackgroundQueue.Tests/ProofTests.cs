using BackgroundQueue.Tests.Naive;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace BackgroundQueue.Tests;

public class ProofTests
{
    // Only a test that is about to fail waits this long.
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    private readonly GatedEmailSender _sender = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Without_background_queue_unsent_emails_are_lost_at_shutdown()
    {
        using var host = await StartHostAsync(services => services.AddSingleton<NaivePlaceOrder>());
        var placeOrder = host.Services.GetRequiredService<NaivePlaceOrder>();

        for (var i = 0; i < 3; i++)
            placeOrder.Place();

        // All three sends have begun, so nothing is missing only because its task hadn't started yet.
        for (var i = 0; i < 3; i++)
            await _sender.NextStartedAsync(Ct).WaitAsync(Limit, Ct);

        // The proof: the sender is still held, and StopAsync finishes anyway. In a real app the process ends here.
        var sentWhenStopped = await StopAsync(host).WaitAsync(Limit, Ct);

        Assert.Empty(sentWhenStopped);
    }

    [Fact]
    public async Task With_background_queue_shutdown_waits_until_every_email_is_sent()
    {
        using var host = await StartHostWithQueueAsync(capacity: 10);
        var placeOrder = host.Services.GetRequiredService<PlaceOrder>();

        var orders = new List<Guid>();
        for (var i = 0; i < 3; i++)
            orders.Add(await placeOrder.PlaceAsync(Ct).WaitAsync(Limit, Ct));

        // The worker is inside the first send, and the other two emails are waiting in the queue.
        Assert.Equal(orders[0], await _sender.NextStartedAsync(Ct).WaitAsync(Limit, Ct));

        var stopping = StopAsync(host);
        Assert.False(stopping.IsCompleted);

        // The proof is in the list StopAsync takes: a host that stopped too early would have taken it before the release,
        // with emails missing.
        _sender.Release();
        var sentWhenStopped = await stopping.WaitAsync(Limit, Ct);

        Assert.Equal(orders, sentWhenStopped);
    }

    [Fact]
    public async Task With_background_queue_a_full_queue_makes_the_caller_wait()
    {
        using var host = await StartHostWithQueueAsync(capacity: 1);
        var placeOrder = host.Services.GetRequiredService<PlaceOrder>();

        // The first email has left the queue and is being sent; the second takes the only place.
        var first = await placeOrder.PlaceAsync(Ct).WaitAsync(Limit, Ct);
        Assert.Equal(first, await _sender.NextStartedAsync(Ct).WaitAsync(Limit, Ct));
        await placeOrder.PlaceAsync(Ct).WaitAsync(Limit, Ct);

        // With room in the queue, PlaceAsync would be finished by the time it returns its task.
        var third = placeOrder.PlaceAsync(Ct);
        Assert.False(third.IsCompleted);

        _sender.Release();
        await third.WaitAsync(Limit, Ct);
    }

    [Fact]
    public async Task With_background_queue_one_failed_email_does_not_stop_the_rest()
    {
        using var host = await StartHostWithQueueAsync(capacity: 10);
        var placeOrder = host.Services.GetRequiredService<PlaceOrder>();
        var refused = await placeOrder.PlaceAsync(Ct).WaitAsync(Limit, Ct);
        var accepted = await placeOrder.PlaceAsync(Ct).WaitAsync(Limit, Ct);

        // The sender is still held, so it knows which order to refuse before any send gets that far.
        _sender.FailFor = refused;
        _sender.Release();
        Assert.Equal(refused, await _sender.NextStartedAsync(Ct).WaitAsync(Limit, Ct));

        // If the failure had ended the worker's loop, this second send would never begin.
        Assert.Equal(accepted, await _sender.NextStartedAsync(Ct).WaitAsync(Limit, Ct));

        // Stopping waits for the worker, so the list is complete.
        var sentWhenStopped = await StopAsync(host).WaitAsync(Limit, Ct);

        Assert.Equal([accepted], sentWhenStopped);
    }

    // Stops the host and takes the list of sent emails at the moment it has stopped.
    private async Task<Guid[]> StopAsync(IHost host)
    {
        await host.StopAsync(Ct);
        return _sender.Sent;
    }

    private Task<IHost> StartHostWithQueueAsync(int capacity) => StartHostAsync(services =>
    {
        services.AddSingleton(new EmailQueue(capacity));
        services.AddSingleton<PlaceOrder>();
        services.AddHostedService<EmailWorker>();
    });

    private async Task<IHost> StartHostAsync(Action<IServiceCollection> addServices)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<IEmailSender>(_sender);
        addServices(builder.Services);

        var host = builder.Build();
        await host.StartAsync(Ct);
        return host;
    }
}
