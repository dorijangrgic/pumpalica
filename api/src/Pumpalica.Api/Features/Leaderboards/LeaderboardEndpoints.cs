using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Http;

namespace Pumpalica.Api.Features.Leaderboards;

public static class LeaderboardEndpoints
{
    public static void MapLeaderboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/groups/{groupId:int}/leaderboard",
                async (int groupId, LeaderboardPeriod? period, ILeaderboardService service, CancellationToken ct) =>
                    (await service.GetAsync(groupId, period ?? LeaderboardPeriod.Week, ct)).ToHttpResult())
            .WithTags("Leaderboards")
            .RequireAuthorization();
    }
}
