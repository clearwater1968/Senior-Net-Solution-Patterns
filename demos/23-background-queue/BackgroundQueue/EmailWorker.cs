using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BackgroundQueue;

public class EmailWorker(EmailQueue queue, IEmailSender sender, ILogger<EmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // stoppingToken is not used on purpose. It fires when the host stops this worker, which is exactly when
        // the emails still in the queue have to go out. The loop ends when the queue is completed and empty.
        await foreach (var orderId in queue.ReadAllAsync())
        {
            try
            {
                await sender.SendAsync(orderId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                // An exception that leaves ExecuteAsync ends this loop, and the emails behind this one stay unsent.
                logger.LogError(ex, "The confirmation email for order {OrderId} was not sent.", orderId);
            }
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        // PATTERN: close the queue, then let the base class wait for ExecuteAsync to finish. This makes the host wait
        // for the emails, up to its shutdown timeout. Without Complete(), the loop above would never end.
        queue.Complete();
        return base.StopAsync(cancellationToken);
    }
}
