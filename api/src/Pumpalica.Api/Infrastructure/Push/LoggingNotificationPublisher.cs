using Microsoft.Extensions.Logging;
using Pumpalica.Api.Application.Notifications;

namespace Pumpalica.Api.Infrastructure.Push;

/// <summary>Development stand-in: logs push notifications instead of sending Web Push messages.</summary>
internal sealed class LoggingNotificationPublisher(ILogger<LoggingNotificationPublisher> logger) : INotificationPublisher, IPushSender
{
    public ValueTask PublishAsync(IReadOnlyCollection<int> userIds, PushMessage message, CancellationToken cancellationToken = default)
    {
        if (userIds.Count > 0)
        {
            logger.LogInformation("Push to users [{Users}]: {Title} – {Body} ({Url})",
                string.Join(", ", userIds), message.Title, message.Body, message.Url);
        }

        return ValueTask.CompletedTask;
    }

    public bool IsConfigured => false;

    public async Task<PushDeliveryReport> SendNowAsync(IReadOnlyCollection<int> userIds, PushMessage message, CancellationToken cancellationToken = default)
    {
        await PublishAsync(userIds, message, cancellationToken);
        return new PushDeliveryReport(0, 0, 0, []);
    }
}
