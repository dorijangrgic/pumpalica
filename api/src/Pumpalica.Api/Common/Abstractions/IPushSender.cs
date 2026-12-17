namespace Pumpalica.Api.Common.Abstractions;

/// <summary>Sends a push right away and reports what the push services answered (used by the test push).</summary>
public interface IPushSender
{
    bool IsConfigured { get; }

    Task<PushDeliveryReport> SendNowAsync(IReadOnlyCollection<int> userIds, PushMessage message, CancellationToken cancellationToken = default);
}

/// <param name="Subscriptions">Subscriptions (devices) found for the users.</param>
/// <param name="Sent">Accepted by the push service.</param>
/// <param name="Removed">Expired subscriptions that were deleted (404/410).</param>
/// <param name="Errors">One line per failed device: push service host, HTTP status and its answer.</param>
public sealed record PushDeliveryReport(int Subscriptions, int Sent, int Removed, IReadOnlyList<string> Errors);
