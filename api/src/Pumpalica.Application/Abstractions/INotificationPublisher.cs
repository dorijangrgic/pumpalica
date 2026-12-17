namespace Pumpalica.Application.Abstractions;

/// <summary>Queues push notifications; delivery happens in the background.</summary>
public interface INotificationPublisher
{
    ValueTask PublishAsync(IReadOnlyCollection<int> userIds, PushMessage message, CancellationToken cancellationToken = default);
}

public sealed record PushMessage(string Title, string Body, string Url, string? Tag = null);
