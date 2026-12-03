using VerticalSlices.Features.CancelOrder;
using VerticalSlices.Features.PlaceOrder;
using VerticalSlices.Orders;

// Program sits outside every slice, so wiring them all up here does not tie one slice to another.
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<OrderStore>();
builder.Services.AddTransient<PlaceOrderHandler>();
builder.Services.AddTransient<CancelOrderHandler>();

var app = builder.Build();
app.MapPlaceOrder();
app.MapCancelOrder();
app.Run();
