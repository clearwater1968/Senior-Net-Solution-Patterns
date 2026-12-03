using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GlobalErrorHandling.Tests.Naive;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace GlobalErrorHandling.Tests;

public class ProofTests
{
    private static readonly PlaceOrder ThreeMugs = new("CUST-42", "MUG-001", 3);

    // The caller's own trace, as its HttpClient or gateway would send it in a W3C traceparent header.
    private const string CallersTraceId = "4bf92f3577b34da6a3ce929d0e0e4736";

    [Fact]
    public async Task Without_global_error_handling_crash_returns_empty_500_without_trace_id()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var app = NaiveOrderingApp.Create(new ThrowingOrderStore());
        await app.StartAsync(cancellationToken);
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var response = await client.PostAsJsonAsync("/orders", ThreeMugs, cancellationToken);

        // The client learns only that something failed: no body, so no ID to quote in a support ticket.
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    [Fact]
    public async Task With_global_error_handling_crash_returns_problem_details_with_callers_trace_id()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = new WebApplicationFactory<Program>();
        await using var crashingApp = factory.WithWebHostBuilder(builder => builder
            .UseEnvironment(Environments.Production)
            .ConfigureTestServices(services => services.AddSingleton<IOrderStore, ThrowingOrderStore>()));
        using var client = crashingApp.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/orders") { Content = JsonContent.Create(ThreeMugs) };
        request.Headers.Add("traceparent", $"00-{CallersTraceId}-00f067aa0ba902b7-01");
        using var response = await client.SendAsync(request, cancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        Assert.Equal(CallersTraceId, problem.GetProperty("traceId").GetString());
    }
}
