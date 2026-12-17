using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Leaderboards;

public static class LeaderboardEndpoints
{
    public static void MapLeaderboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/groups/{groupId:int}/leaderboard",
                async (int groupId, LeaderboardPeriod? period, HttpContext http, ILeaderboardService service, CancellationToken ct) =>
                    (await service.GetAsync(http.User.GetUserId(), groupId, period ?? LeaderboardPeriod.Week, ct)).ToHttpResult())
            .WithTags("Leaderboards")
            .RequireAuthorization();
    }
}
