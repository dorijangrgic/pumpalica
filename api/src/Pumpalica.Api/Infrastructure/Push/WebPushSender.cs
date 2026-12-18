using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pumpalica.Api.Application.Notifications;
using Pumpalica.Api.Infrastructure.Persistence;
using Subscription = Pumpalica.Api.Domain.Entities.PushSubscription;
using System.Net;
using System.Text.Json;
using WebPushMessage = Lib.Net.Http.WebPush.PushMessage;
using WebPushSubscription = Lib.Net.Http.WebPush.PushSubscription;

namespace Pumpalica.Api.Infrastructure.Push;

/// <summary>
/// Sends a notification to every browser the users subscribed from (Web Push with VAPID).
/// Subscriptions the push service no longer knows (404/410) are deleted.
/// </summary>
internal sealed class WebPushSender(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    IOptions<PushOptions> options,
    ILogger<WebPushSender> logger) : IPushSender
{
    public const string HttpClientName = "webpush";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly PushOptions _options = options.Value;

    public bool IsConfigured => true;

    public async Task<PushDeliveryReport> SendNowAsync(IReadOnlyCollection<int> userIds, Application.Notifications.PushMessage message, CancellationToken cancellationToken = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PumpalicaDbContext>();
        var subscriptions = await db.Set<Subscription>()
            .Where(s => userIds.Contains(s.UserId))
            .ToListAsync(cancellationToken);
        if (subscriptions.Count == 0)
        {
            logger.LogInformation("Push \"{Title}\": no subscriptions for users [{Users}]", message.Title, string.Join(", ", userIds));
            return new PushDeliveryReport(0, 0, 0, []);
        }

        var client = new PushServiceClient(httpClientFactory.CreateClient(HttpClientName))
        {
            DefaultAuthentication = new VapidAuthentication(_options.PublicKey, _options.PrivateKey) { Subject = _options.Subject }
        };
        var pushMessage = ToPushMessage(message);
        var gone = new List<Subscription>();
        var errors = new List<string>();
        foreach (var subscription in subscriptions)
        {
            var host = Uri.TryCreate(subscription.Endpoint, UriKind.Absolute, out var uri) ? uri.Host : "?";
            try
            {
                await client.RequestPushMessageDeliveryAsync(ToTarget(subscription), pushMessage, cancellationToken);
            }
            catch (PushServiceClientException exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
            {
                gone.Add(subscription);
                errors.Add($"{host}: {(int)exception.StatusCode} pretplata je istekla i obrisana");
            }
            catch (PushServiceClientException exception)
            {
                logger.LogWarning("Push to {Host} for user {UserId} failed: {Status} {Reason}",
                    host, subscription.UserId, (int)exception.StatusCode, exception.Message);
                errors.Add($"{host}: {(int)exception.StatusCode} {exception.Message}");
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Push to {Host} for user {UserId} failed", host, subscription.UserId);
                errors.Add($"{host}: {exception.GetType().Name} {exception.Message}");
            }
        }

        if (gone.Count > 0)
        {
            db.Set<Subscription>().RemoveRange(gone);
            await db.SaveChangesAsync(cancellationToken);
        }

        var sent = subscriptions.Count - errors.Count;
        logger.LogInformation("Push \"{Title}\": {Sent}/{Total} subscriptions accepted, {Removed} removed",
            message.Title, sent, subscriptions.Count, gone.Count);
        return new PushDeliveryReport(subscriptions.Count, sent, gone.Count, errors);
    }

    private static WebPushSubscription ToTarget(Subscription subscription)
    {
        var target = new WebPushSubscription { Endpoint = subscription.Endpoint };
        target.SetKey(PushEncryptionKeyName.P256DH, subscription.P256dh);
        target.SetKey(PushEncryptionKeyName.Auth, subscription.Auth);
        return target;
    }

    /// <summary>Payload in the shape the Angular service worker shows as a notification and opens on click.</summary>
    private WebPushMessage ToPushMessage(Application.Notifications.PushMessage message)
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

        return new WebPushMessage(JsonSerializer.Serialize(payload, Json))
        {
            // A newer message with the same topic replaces one the device has not received yet.
            Topic = message.Tag is { Length: <= 32 } tag ? tag : null,
            TimeToLive = (int)TimeSpan.FromHours(12).TotalSeconds,
            Urgency = PushMessageUrgency.Normal
        };
    }
}
