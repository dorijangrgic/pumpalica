using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Push;

internal sealed class PushSubscriptionRepository(PumpalicaDbContext db) : IPushSubscriptionRepository
{
    public Task<PushSubscription?> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default) =>
        db.Set<PushSubscription>().AsTracking().SingleOrDefaultAsync(s => s.Endpoint == endpoint, cancellationToken);

    public void Add(PushSubscription subscription) => db.Set<PushSubscription>().Add(subscription);

    public void Remove(PushSubscription subscription) => db.Set<PushSubscription>().Remove(subscription);
}
