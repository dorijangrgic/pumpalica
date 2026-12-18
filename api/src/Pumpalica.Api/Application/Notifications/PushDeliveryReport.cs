namespace Pumpalica.Api.Application.Notifications;

/// <param name="Subscriptions">Subscriptions (devices) found for the users.</param>
/// <param name="Sent">Accepted by the push service.</param>
/// <param name="Removed">Expired subscriptions that were deleted (404/410).</param>
/// <param name="Errors">One line per failed device: push service host, HTTP status and its answer.</param>
public sealed record PushDeliveryReport(int Subscriptions, int Sent, int Removed, IReadOnlyList<string> Errors);
