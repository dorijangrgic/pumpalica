using Pumpalica.Domain.Entities;

namespace Pumpalica.Application.Features.Push;

public interface IPushSubscriptionRepository
{
    Task<PushSubscription?> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default);

    void Add(PushSubscription subscription);

    void Remove(PushSubscription subscription);
}
