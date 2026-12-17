using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Push;

public interface IPushSubscriptionService
{
    Task<Result> SubscribeAsync(int userId, SubscribeRequest request, CancellationToken cancellationToken);
    Task<Result> UnsubscribeAsync(int userId, UnsubscribeRequest request, CancellationToken cancellationToken);
    Task<Result<TestPushResponse>> SendTestAsync(int userId, CancellationToken cancellationToken);
}

internal sealed class PushSubscriptionService(
    IPushSubscriptionRepository repository,
    IUnitOfWork unitOfWork,
    IPushSender pushSender,
    TimeProvider timeProvider) : IPushSubscriptionService
{
    public async Task<Result> SubscribeAsync(int userId, SubscribeRequest request, CancellationToken cancellationToken)
    {
        // An endpoint belongs to one browser; if another user logs in on it, the subscription moves to them.
        var subscription = await repository.GetByEndpointAsync(request.Endpoint, cancellationToken);
        if (subscription is null)
        {
            subscription = new PushSubscription
            {
                Endpoint = request.Endpoint,
                CreatedAt = timeProvider.GetUtcNow().UtcDateTime
            };
            repository.Add(subscription);
        }

        subscription.UserId = userId;
        subscription.P256dh = request.Keys.P256dh;
        subscription.Auth = request.Keys.Auth;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UnsubscribeAsync(int userId, UnsubscribeRequest request, CancellationToken cancellationToken)
    {
        var subscription = await repository.GetByEndpointAsync(request.Endpoint, cancellationToken);
        if (subscription is not null && subscription.UserId == userId)
        {
            repository.Remove(subscription);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result<TestPushResponse>> SendTestAsync(int userId, CancellationToken cancellationToken)
    {
        if (!pushSender.IsConfigured)
        {
            return PushErrors.NotConfigured;
        }

        var report = await pushSender.SendNowAsync([userId], Common.Notifications.Test(), cancellationToken);
        return new TestPushResponse(report.Subscriptions, report.Sent, report.Removed, report.Errors);
    }
}

public static class PushErrors
{
    public static readonly Error NotConfigured =
        Error.Conflict("push.not_configured", "Server nema VAPID ključeve, pa ne šalje obavijesti.");
}
