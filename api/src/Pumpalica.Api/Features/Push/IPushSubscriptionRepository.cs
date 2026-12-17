using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Push;

public interface IPushSubscriptionRepository
{
    Task<PushSubscription?> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default);

    void Add(PushSubscription subscription);

    void Remove(PushSubscription subscription);
}
