using Pumpalica.Api.Application.Identity;
using Pumpalica.Api.Application.Notifications;
using Pumpalica.Api.Application.Persistence;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Features.Push.SendTest;
using Pumpalica.Api.Features.Push.Subscribe;
using Pumpalica.Api.Features.Push.Unsubscribe;

namespace Pumpalica.Api.Features.Push;

internal sealed class PushSubscriptionService(
    IPushSubscriptionRepository repository,
    IUnitOfWork unitOfWork,
    IPushSender pushSender,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IPushSubscriptionService
{
    public async Task<Result> SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken)
    {
        // An endpoint belongs to one browser; if another user logs in on it, the subscription moves to them.
        var subscription = await repository.GetByEndpointAsync(request.Endpoint, cancellationToken);
        if (subscription is null)
        {
            subscription = PushSubscription.Create(request.Endpoint, timeProvider.GetUtcNow().UtcDateTime);
            repository.Add(subscription);
        }

        subscription.AssignTo(currentUser.Id, request.Keys.P256dh, request.Keys.Auth);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> UnsubscribeAsync(UnsubscribeRequest request, CancellationToken cancellationToken)
    {
        var subscription = await repository.GetByEndpointAsync(request.Endpoint, cancellationToken);
        if (subscription is not null && subscription.UserId == currentUser.Id)
        {
            repository.Remove(subscription);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result<TestPushResponse>> SendTestAsync(CancellationToken cancellationToken)
    {
        if (!pushSender.IsConfigured)
        {
            return PushErrors.NotConfigured;
        }

        var report = await pushSender.SendNowAsync([currentUser.Id], NotificationTexts.Test(), cancellationToken);
        return TestPushResponse.From(report);
    }
}
