using System.Text.Json;
using Idempotency;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// The connection string comes from configuration only; the tests set ConnectionStrings:OrderFlow.
builder.Services.AddDbContext<IdempotencyDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("OrderFlow")));
builder.Services.AddSingleton<IPaymentGateway, StandInPaymentGateway>();

var app = builder.Build();

// The header is required: a request without it gets the framework's own 400, so nothing charges without a key.
app.MapPost("/payments", async ([FromHeader(Name = "Idempotency-Key")] string key, PaymentRequest request,
    IdempotencyDbContext db, IPaymentGateway gateway, CancellationToken cancellationToken) =>
{
    // 1. Claim the key, with no response yet.
    var record = new IdempotencyRecord(key, DateTimeOffset.UtcNow);
    db.IdempotencyRecords.Add(record);
    try
    {
        // PATTERN: the insert claims the key before any money moves. The primary key lets only one request
        // claim it, so a retry, even one sent while the first is still charging, can never reach the charge.
        await db.SaveChangesAsync(cancellationToken);
    }
    catch (DbUpdateException duplicate) when (duplicate.IsUniqueViolation())
    {
        // Someone holds the key. Answer from what they stored, or say they're not finished yet.
        db.ChangeTracker.Clear();
        var existing = await db.IdempotencyRecords.AsNoTracking().SingleAsync(r => r.Key == key, cancellationToken);
        return existing.StatusCode is int statusCode
            ? Results.Text(existing.ResponseBody, "application/json", statusCode: statusCode)
            : Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "A request with this key is in progress");
    }

    // 2. Charge. No catch releases the claim when this throws (see the note's trade-offs).
    await gateway.ChargeAsync(request.OrderId, request.Amount, request.Currency, cancellationToken);

    // 3. Store the response on the claim, then send it: a retry gets these same bytes back.
    var body = JsonSerializer.Serialize(new PaymentCreated(Guid.NewGuid()), JsonSerializerOptions.Web);
    record.Complete(StatusCodes.Status201Created, body);
    await db.SaveChangesAsync(cancellationToken);
    return Results.Text(body, "application/json", statusCode: StatusCodes.Status201Created);
});

app.Run();
