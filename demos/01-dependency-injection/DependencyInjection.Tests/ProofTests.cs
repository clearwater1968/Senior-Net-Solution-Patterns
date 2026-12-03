using DependencyInjection.Tests.Naive;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DependencyInjection.Tests;

public class ProofTests
{
    [Fact]
    public void Without_correct_lifetimes_singleton_captures_scoped_unit_of_work()
    {
        // Default options: no scope validation, as outside Development. The container builds happily.
        using var provider = new ServiceCollection()
            .AddNaiveOrdering()
            .BuildServiceProvider();

        PlaceOrderInNewScope(provider, "ORD-1");
        var secondRequestPending = PlaceOrderInNewScope(provider, "ORD-2");

        // The second request's unit of work still holds the first request's order:
        // both scopes got the same OrderingUnitOfWork, captured by the singleton.
        Assert.Equal(["ORD-1", "ORD-2"], secondRequestPending);
    }

    [Fact]
    public void With_correct_lifetimes_each_request_gets_its_own_unit_of_work()
    {
        // The options ASP.NET Core turns on in Development: check lifetimes when the container is built.
        var validating = new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true };

        using var provider = new ServiceCollection()
            .AddOrdering()
            .BuildServiceProvider(validating);

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();
        Assert.NotSame(
            firstScope.ServiceProvider.GetRequiredService<OrderingUnitOfWork>(),
            secondScope.ServiceProvider.GetRequiredService<OrderingUnitOfWork>());

        PlaceOrderInNewScope(provider, "ORD-1");
        var secondRequestPending = PlaceOrderInNewScope(provider, "ORD-2");
        Assert.Equal(["ORD-2"], secondRequestPending);

        // The same validation catches the captive dependency at startup, before any request runs.
        // ValidateOnBuild collects every broken registration in an AggregateException.
        var startupFailure = Assert.Throws<AggregateException>(() =>
            new ServiceCollection().AddNaiveOrdering().BuildServiceProvider(validating));
        var captiveDependency = Assert.IsType<InvalidOperationException>(Assert.Single(startupFailure.InnerExceptions));
        Assert.Contains("Cannot consume scoped service", captiveDependency.Message);
    }

    private static IReadOnlyList<string> PlaceOrderInNewScope(IServiceProvider provider, string orderNumber)
    {
        // One scope stands in for one HTTP request.
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<OrderPlacementService>();
        return service.PlaceOrder(orderNumber);
    }
}
