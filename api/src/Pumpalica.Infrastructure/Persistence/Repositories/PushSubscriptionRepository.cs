using Pumpalica.Application.Features.Push;
using Pumpalica.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Pumpalica.Infrastructure.Persistence.Repositories;

internal sealed class PushSubscriptionRepository(PumpalicaDbContext db) : IPushSubscriptionRepository
{
    public Task<PushSubscription?> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default) =>
        db.PushSubscriptions.SingleOrDefaultAsync(s => s.Endpoint == endpoint, cancellationToken);

    public void Add(PushSubscription subscription) => db.PushSubscriptions.Add(subscription);

    public void Remove(PushSubscription subscription) => db.PushSubscriptions.Remove(subscription);
}
