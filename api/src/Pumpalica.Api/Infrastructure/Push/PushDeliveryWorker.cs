using Pumpalica.Api.Application.Notifications;


namespace Pumpalica.Api.Infrastructure.Push;

/// <summary>Sends queued notifications in the background, so nobody waits for push services.</summary>
internal sealed class PushDeliveryWorker(
    PushQueue queue,
    IPushSender sender,
    ILogger<PushDeliveryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await sender.SendNowAsync(job.UserIds, job.Message, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Push delivery failed: {Title}", job.Message.Title);
            }
        }
    }
}
