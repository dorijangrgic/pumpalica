using Pumpalica.Api.Common;

namespace Pumpalica.Api.Features.Push;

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

        // Sends a test push to all of my devices right away and returns what the push services answered.
        app.MapPost("/api/push/test", async (HttpContext http, IPushSubscriptionService service, CancellationToken ct) =>
                (await service.SendTestAsync(http.User.GetUserId(), ct)).ToHttpResult())
            .WithTags("Push")
            .RequireAuthorization();
    }
}
