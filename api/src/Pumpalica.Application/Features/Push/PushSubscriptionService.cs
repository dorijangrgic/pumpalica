using Pumpalica.Application.Abstractions;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;

namespace Pumpalica.Application.Features.Push;

public interface IPushSubscriptionService
{
    Task<Result> SubscribeAsync(int userId, SubscribeRequest request, CancellationToken cancellationToken);
    Task<Result> UnsubscribeAsync(int userId, UnsubscribeRequest request, CancellationToken cancellationToken);
}

internal sealed class PushSubscriptionService(
    IPushSubscriptionRepository repository,
    IUnitOfWork unitOfWork,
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
}
