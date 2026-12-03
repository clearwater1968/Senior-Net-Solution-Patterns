using MediatorPipeline.Tests.Naive;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Testing;
using Xunit;

namespace MediatorPipeline.Tests;

public class ProofTests
{
    [Fact]
    public void Without_pipeline_forgotten_validation_lets_invalid_cancel_through()
    {
        var store = new OrderStore();
        var logger = new FakeLogger<NaiveCancelOrderHandler>();

        var result = new NaiveCancelOrderHandler(store, logger).Handle(new CancelOrder(OrderId: ""));

        // The copied logging ran, but the validation was never copied: an empty order ID is "cancelled".
        Assert.True(result.IsSuccess);
        Assert.Equal([""], store.CancelledOrderIds);
        Assert.Equal("CancelOrder: ok", Assert.Single(logger.Collector.GetSnapshot()).Message);
    }

    [Fact]
    public async Task With_pipeline_every_handler_is_validated_and_logged()
    {
        using var provider = new ServiceCollection()
            .AddFakeLogging()
            .AddOrdering()
            .BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<Dispatcher>();
        var ct = TestContext.Current.CancellationToken;

        // Neither handler has a line of validation or logging; the steps registered once cover both.
        var placed = await dispatcher.Send<PlaceOrder, string>(new PlaceOrder(Customer: "", Quantity: 0), ct);
        var cancelled = await dispatcher.Send<CancelOrder, string>(new CancelOrder(OrderId: ""), ct);

        Assert.Equal(ErrorKind.Validation, placed.Error?.Kind);
        Assert.Equal(ErrorKind.Validation, cancelled.Error?.Kind);

        // Validation short-circuited before either handler ran, so nothing reached the store.
        var store = provider.GetRequiredService<OrderStore>();
        Assert.Empty(store.Orders);
        Assert.Empty(store.CancelledOrderIds);

        // Logging is the outer step, so it saw both validation failures: one entry per request type.
        var log = provider.GetFakeLogCollector().GetSnapshot().Select(record => record.Message);
        Assert.Equal(["PlaceOrder: validation", "CancelOrder: validation"], log);
    }
}
