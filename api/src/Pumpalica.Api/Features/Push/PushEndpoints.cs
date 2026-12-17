using Pumpalica.Api.Common;
using Pumpalica.Api.Features.Push.Subscribe;
using Pumpalica.Api.Features.Push.Unsubscribe;

namespace Pumpalica.Api.Features.Push;

public static class PushEndpoints
{
    public static void MapPushEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/push/subscriptions").WithTags("Push").RequireAuthorization();

        group.MapPost("/", async (SubscribeRequest request, IPushSubscriptionService service, CancellationToken ct) =>
                (await service.SubscribeAsync(request, ct)).ToHttpResult())
            .Validate<SubscribeRequest>();

        group.MapPost("/remove", async (UnsubscribeRequest request, IPushSubscriptionService service, CancellationToken ct) =>
                (await service.UnsubscribeAsync(request, ct)).ToHttpResult())
            .Validate<UnsubscribeRequest>();

        // Sends a test push to all of my devices right away and returns what the push services answered.
        app.MapPost("/api/push/test", async (IPushSubscriptionService service, CancellationToken ct) =>
                (await service.SendTestAsync(ct)).ToHttpResult())
            .WithTags("Push")
            .RequireAuthorization();
    }
}
