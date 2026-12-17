using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Features.Leaderboards.Get;

namespace Pumpalica.Api.Features.Leaderboards;

public interface ILeaderboardService
{
    Task<Result<LeaderboardResponse>> GetAsync(int groupId, LeaderboardPeriod period, CancellationToken cancellationToken);
}
