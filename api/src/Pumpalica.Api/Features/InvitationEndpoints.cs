using Pumpalica.Api.Common;
using Pumpalica.Application.Features.Invitations;

namespace Pumpalica.Api.Features;

public static class InvitationEndpoints
{
    public static void MapInvitationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/invitations").WithTags("Invitations");

        // Public: the invitation page is shown before the user logs in or registers.
        group.MapGet("/{token}", async (string token, IInvitationService service, CancellationToken ct) =>
            (await service.PreviewAsync(token, ct)).ToHttpResult());

        group.MapPost("/{token}/accept", async (string token, HttpContext http, IInvitationService service, CancellationToken ct) =>
                (await service.AcceptAsync(http.User.GetUserId(), token, ct)).ToHttpResult())
            .RequireAuthorization();
    }
}
