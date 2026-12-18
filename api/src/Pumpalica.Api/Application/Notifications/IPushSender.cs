namespace Pumpalica.Api.Application.Notifications;

/// <summary>Sends a push right away and reports what the push services answered (used by the test push).</summary>
public interface IPushSender
{
    bool IsConfigured { get; }

    Task<PushDeliveryReport> SendNowAsync(IReadOnlyCollection<int> userIds, PushMessage message, CancellationToken cancellationToken = default);
}
