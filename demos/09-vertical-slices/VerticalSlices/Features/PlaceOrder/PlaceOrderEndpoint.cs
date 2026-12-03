namespace VerticalSlices.Features.PlaceOrder;

public static class PlaceOrderEndpoint
{
    // The endpoint calls its own handler directly: no dispatcher sits between them.
    public static void MapPlaceOrder(this IEndpointRouteBuilder app) =>
        app.MapPost("/orders", (PlaceOrderRequest request, PlaceOrderHandler handler) =>
        {
            var order = handler.Handle(request);
            return TypedResults.Created($"/orders/{order.Id}", order);
        });
}
