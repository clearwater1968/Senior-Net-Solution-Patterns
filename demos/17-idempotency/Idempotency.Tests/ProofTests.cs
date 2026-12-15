using System.Net;
using System.Net.Http.Json;
using Idempotency.Tests.Naive;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Idempotency.Tests;

// Two halves, two proof pairs: Notifications gets the same OrderPlaced twice, and a client retries POST /payments
// with the same Idempotency-Key. xUnit makes a new instance per test, so each test gets its own database.
public class ProofTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private readonly string _connectionString = postgres.NewDatabaseConnectionString();

    [Fact]
    public async Task Without_idempotency_a_redelivered_message_creates_two_notifications()
    {
        var ct = TestContext.Current.CancellationToken;
        await CreateDatabaseAsync(ct);
        var orderPlaced = new OrderPlaced(Guid.NewGuid(), Guid.NewGuid(), Total: 49.90m);

        await using (var db = NewDbContext())
            await new NaiveOrderPlacedHandler(db).HandleAsync(orderPlaced, ct);
        await using (var db = NewDbContext())
            await new NaiveOrderPlacedHandler(db).HandleAsync(orderPlaced, ct);

        await using (var db = NewDbContext())
            Assert.Equal(2, await db.Notifications.CountAsync(ct));
    }

    [Fact]
    public async Task With_idempotency_a_redelivered_message_creates_one_notification()
    {
        var ct = TestContext.Current.CancellationToken;
        await CreateDatabaseAsync(ct);
        var orderPlaced = new OrderPlaced(Guid.NewGuid(), Guid.NewGuid(), Total: 49.90m);

        await using (var db = NewDbContext())
            await new OrderPlacedHandler(db).HandleAsync(orderPlaced, ct);
        await using (var db = NewDbContext())
            await new OrderPlacedHandler(db).HandleAsync(orderPlaced, ct);

        await using (var db = NewDbContext())
            Assert.Equal(1, await db.Notifications.CountAsync(ct));
    }

    [Fact]
    public async Task Without_idempotency_key_a_retried_payment_is_charged_twice()
    {
        var ct = TestContext.Current.CancellationToken;
        var gateway = new CountingPaymentGateway();
        await using var app = await NaivePaymentsApi.StartAsync(gateway);
        using var client = app.GetTestClient();

        // The client timed out on the first try and retries with the same key, as it should.
        var key = Guid.NewGuid().ToString();
        await PostPaymentAsync(client, key, ct);
        await PostPaymentAsync(client, key, ct);

        Assert.Equal(2, gateway.Charges);
    }

    [Fact]
    public async Task With_idempotency_key_a_retried_payment_is_charged_once_and_gets_the_same_response()
    {
        var ct = TestContext.Current.CancellationToken;
        await CreateDatabaseAsync(ct);
        var gateway = new CountingPaymentGateway();
        await using var factory = new WebApplicationFactory<Program>();
        using var client = WithTestSetup(factory, gateway).CreateClient();

        var key = Guid.NewGuid().ToString();
        var first = await PostPaymentAsync(client, key, ct);
        var retry = await PostPaymentAsync(client, key, ct);

        // The retry is answered from the stored response: no second charge, and the same payment ID.
        Assert.Equal(1, gateway.Charges);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(first.StatusCode, retry.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(ct), await retry.Content.ReadAsStringAsync(ct));
    }

    [Fact]
    public async Task With_idempotency_key_a_repeat_while_the_first_is_charging_gets_409()
    {
        var ct = TestContext.Current.CancellationToken;
        await CreateDatabaseAsync(ct);
        var gateway = new WaitingPaymentGateway();
        await using var factory = new WebApplicationFactory<Program>();
        using var client = WithTestSetup(factory, gateway).CreateClient();

        // The first request claims the key and then waits inside the charge until the test releases it.
        var key = Guid.NewGuid().ToString();
        var first = PostPaymentAsync(client, key, ct);
        await gateway.ChargeStarted.WaitAsync(TimeSpan.FromSeconds(10), ct);

        var repeat = await PostPaymentAsync(client, key, ct);

        gateway.ReleaseCharge();
        Assert.Equal(HttpStatusCode.Conflict, repeat.StatusCode);
        var problem = await repeat.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        Assert.Equal("A request with this key is in progress", problem?.Title);
        Assert.Equal(HttpStatusCode.Created, (await first).StatusCode);
        Assert.Equal(1, gateway.Charges);
    }

    // The demo's real Program.cs; the test adds only its database and its payment gateway.
    // Disposing the factory also disposes the one WithWebHostBuilder derives from it.
    private WebApplicationFactory<Program> WithTestSetup(WebApplicationFactory<Program> factory, IPaymentGateway gateway) =>
        factory.WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:OrderFlow", _connectionString)
            .UseSetting("Logging:LogLevel:Default", "Warning") // or EF Core's SQL logs flood dotnet test
            // EF Core logs the duplicate-key insert as a failed command and a failed save before the endpoint
            // catches it. Here that is the expected path, so the logs would only look like a failing test.
            .UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore", "None")
            .ConfigureTestServices(services => services.AddSingleton(gateway)));

    private static Task<HttpResponseMessage> PostPaymentAsync(HttpClient client, string key, CancellationToken ct) =>
        client.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/payments")
        {
            Headers = { { "Idempotency-Key", key } },
            Content = JsonContent.Create(new PaymentRequest("ORDER-1001", 49.90m, "EUR")),
        }, ct);

    private IdempotencyDbContext NewDbContext() =>
        new(new DbContextOptionsBuilder<IdempotencyDbContext>().UseNpgsql(_connectionString).Options);

    private async Task CreateDatabaseAsync(CancellationToken ct)
    {
        await using var db = NewDbContext();
        await db.Database.EnsureCreatedAsync(ct);
    }
}
