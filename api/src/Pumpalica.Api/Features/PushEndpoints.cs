using Pumpalica.Api.Common;
using Pumpalica.Application.Features.Push;

namespace Pumpalica.Api.Features;

public static class PushEndpoints
{
    public static void MapPushEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/push/subscriptions").WithTags("Push").RequireAuthorization();

        group.MapPost("/", async (SubscribeRequest request, HttpContext http, IPushSubscriptionService service, CancellationToken ct) =>
                (await service.SubscribeAsync(http.User.GetUserId(), request, ct)).ToHttpResult())
            .Validate<SubscribeRequest>();

        group.MapPost("/remove", async (UnsubscribeRequest request, HttpContext http, IPushSubscriptionService service, CancellationToken ct) =>
                (await service.UnsubscribeAsync(http.User.GetUserId(), request, ct)).ToHttpResult())
            .Validate<UnsubscribeRequest>();
    }
}
