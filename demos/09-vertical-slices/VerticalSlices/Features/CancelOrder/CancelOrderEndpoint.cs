using Microsoft.AspNetCore.Http.HttpResults;

namespace VerticalSlices.Features.CancelOrder;

public static class CancelOrderEndpoint
{
    public static void MapCancelOrder(this IEndpointRouteBuilder app) =>
        app.MapPost("/orders/{orderId:guid}/cancel", Results<NoContent, NotFound> (Guid orderId, CancelOrderHandler handler) =>
            handler.Handle(new CancelOrderRequest(orderId)) ? TypedResults.NoContent() : TypedResults.NotFound());
}
