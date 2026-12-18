namespace Pumpalica.Api.Application.Notifications;

/// <summary>Queues push notifications; delivery happens in the background.</summary>
public interface INotificationPublisher
{
    ValueTask PublishAsync(IReadOnlyCollection<int> userIds, PushMessage message, CancellationToken cancellationToken = default);
}
