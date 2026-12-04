using Microsoft.EntityFrameworkCore;
using OptimisticConcurrency;

var builder = WebApplication.CreateBuilder(args);

// The connection string comes from configuration only; the tests set ConnectionStrings:Inventory.
// The options callback runs when the first DbContext is created, not here.
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Inventory")));

var app = builder.Build();

app.MapPost("/stock-items/{id:guid}/reservations", async (Guid id, InventoryDbContext db, CancellationToken cancellationToken) =>
{
    // Tracked, so SaveChanges writes the new Available back.
    var item = await db.StockItems.FindAsync([id], cancellationToken);
    if (item is null)
        return Results.NotFound();

    if (!item.Reserve())
        return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Out of stock");

    try
    {
        await db.SaveChangesAsync(cancellationToken);
    }
    // PATTERN: the UPDATE matched 0 rows because Version (xmin) moved since this request read the item: another
    // reservation saved first. Tell the client to reload and try again instead of overwriting that reservation.
    catch (DbUpdateConcurrencyException)
    {
        return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "The stock changed; try again");
    }

    return Results.Ok(new { item.Id, item.Available });
});

app.Run();
