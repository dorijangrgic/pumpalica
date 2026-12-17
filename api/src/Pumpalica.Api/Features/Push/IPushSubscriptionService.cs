using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Features.Push.SendTest;
using Pumpalica.Api.Features.Push.Subscribe;
using Pumpalica.Api.Features.Push.Unsubscribe;

namespace Pumpalica.Api.Features.Push;

public interface IPushSubscriptionService
{
    Task<Result> SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken);
    Task<Result> UnsubscribeAsync(UnsubscribeRequest request, CancellationToken cancellationToken);
    Task<Result<TestPushResponse>> SendTestAsync(CancellationToken cancellationToken);
}
