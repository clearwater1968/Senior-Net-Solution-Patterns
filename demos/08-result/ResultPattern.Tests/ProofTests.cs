using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ResultPattern.Tests;

public class ProofTests
{
    // The demo's stock holds 2 of this product (see Program.cs); every order here asks for 3.
    private const string ProductId = "KEYBOARD-01";
    private static readonly object OrderForThree = new { ProductId, Quantity = 3 };

    private const string OutOfStockType = "https://orderflow.example/errors/out-of-stock";

    [Fact]
    public async Task With_result_out_of_stock_returns_409_problem_without_exception()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        // Count exceptions thrown by the demo's own code while the request runs. Framework code
        // may throw and catch internally; filtering on the demo's assembly keeps that out.
        var thrownByDemo = 0;
        EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs> count = (_, e) =>
        {
            if (e.Exception.TargetSite?.DeclaringType?.Assembly == typeof(Program).Assembly)
                Interlocked.Increment(ref thrownByDemo);
        };

        AppDomain.CurrentDomain.FirstChanceException += count;
        HttpResponseMessage response;
        try
        {
            response = await client.PostAsJsonAsync("/orders", OrderForThree, TestContext.Current.CancellationToken);
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= count;
        }

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.Equal(OutOfStockType, problem?.Type);
        Assert.Equal(0, thrownByDemo);
    }
}
