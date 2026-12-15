namespace PubSub.Tests.Naive;

// The obvious first version: placing an order calls Notifications itself. It works, until Inventory also
// needs to hear about new orders and this class gains a second dependency and a second call.
public class NaivePlaceOrder(NaiveNotificationSender notificationSender)
{
    public async Task<Guid> PlaceAsync(CancellationToken ct)
    {
        var orderId = Guid.NewGuid();
        await notificationSender.SendOrderConfirmationAsync(orderId, ct);
        return orderId;
    }
}
