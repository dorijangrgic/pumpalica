using System.Net;
using System.Text.Json;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pumpalica.Api.Infrastructure.Persistence;
using Subscription = Pumpalica.Api.Domain.Entities.PushSubscription;

namespace Pumpalica.Api.Infrastructure.Push;

/// <summary>
/// Sends queued notifications to every browser the users subscribed from (Web Push with VAPID).
/// Subscriptions the push service no longer knows (404/410) are deleted.
/// </summary>
internal sealed class PushDeliveryWorker(
    PushQueue queue,
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    IOptions<PushOptions> options,
    ILogger<PushDeliveryWorker> logger) : BackgroundService
{
    public const string HttpClientName = "webpush";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly PushOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var client = new PushServiceClient(httpClientFactory.CreateClient(HttpClientName))
        {
            DefaultAuthentication = new VapidAuthentication(_options.PublicKey, _options.PrivateKey) { Subject = _options.Subject }
        };

        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await DeliverAsync(client, job, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Push delivery failed: {Title}", job.Message.Title);
            }
        }
    }

    private async Task DeliverAsync(PushServiceClient client, PushJob job, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PumpalicaDbContext>();
        var subscriptions = await db.Set<Subscription>()
            .Where(s => job.UserIds.Contains(s.UserId))
            .ToListAsync(cancellationToken);
        if (subscriptions.Count == 0)
        {
            return;
        }

        var message = ToPushMessage(job.Message);
        var gone = new List<Subscription>();
        foreach (var subscription in subscriptions)
        {
            try
            {
                await client.RequestPushMessageDeliveryAsync(ToTarget(subscription), message, cancellationToken);
            }
            catch (PushServiceClientException exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
            {
                gone.Add(subscription);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Push to subscription {SubscriptionId} of user {UserId} failed", subscription.Id, subscription.UserId);
            }
        }

        if (gone.Count > 0)
        {
            db.Set<Subscription>().RemoveRange(gone);
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Removed {Count} expired push subscriptions", gone.Count);
        }

        logger.LogInformation("Push \"{Title}\" sent to {Count} subscriptions", job.Message.Title, subscriptions.Count - gone.Count);
    }

    private static PushSubscription ToTarget(Subscription subscription)
    {
        var target = new PushSubscription { Endpoint = subscription.Endpoint };
        target.SetKey(PushEncryptionKeyName.P256DH, subscription.P256dh);
        target.SetKey(PushEncryptionKeyName.Auth, subscription.Auth);
        return target;
    }

    /// <summary>Payload in the shape the Angular service worker shows as a notification and opens on click.</summary>
    private PushMessage ToPushMessage(Common.Abstractions.PushMessage message)
    {
        var payload = new
        {
            notification = new
            {
                title = message.Title,
                body = message.Body,
                icon = _options.Icon,
                badge = _options.Icon,
                tag = message.Tag,
                renotify = message.Tag is not null,
                data = new
                {
                    onActionClick = new
                    {
                        @default = new { operation = "navigateLastFocusedOrOpen", url = message.Url }
                    }
                }
            }
        };

        return new PushMessage(JsonSerializer.Serialize(payload, Json))
        {
            // A newer message with the same topic replaces one the device has not received yet.
            Topic = message.Tag is { Length: <= 32 } tag ? tag : null,
            TimeToLive = (int)TimeSpan.FromHours(12).TotalSeconds,
            Urgency = PushMessageUrgency.Normal
        };
    }
}
