using Pumpalica.Api.Application.Notifications;
using System.Threading.Channels;

namespace Pumpalica.Api.Infrastructure.Push;

public sealed record PushJob(IReadOnlyCollection<int> UserIds, PushMessage Message);

/// <summary>
/// In-memory queue between the request (or background job) that raises a notification and
/// <see cref="PushDeliveryWorker"/>, so nobody waits for push services.
/// </summary>
internal sealed class PushQueue : INotificationPublisher
{
    private readonly Channel<PushJob> _channel = Channel.CreateBounded<PushJob>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    public ChannelReader<PushJob> Reader => _channel.Reader;

    public ValueTask PublishAsync(IReadOnlyCollection<int> userIds, PushMessage message, CancellationToken cancellationToken = default)
    {
        if (userIds.Count > 0)
        {
            _channel.Writer.TryWrite(new PushJob(userIds.Distinct().ToList(), message));
        }

        return ValueTask.CompletedTask;
    }
}
