using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Features.Leaderboards.Shared;

namespace Pumpalica.Api.Features.Leaderboards;

public interface ILeaderboardRepository
{
    Task<Group?> GetGroupReadOnlyAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Active members with their users.</summary>
    Task<List<GroupMember>> GetActiveMembersReadOnlyAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Points earned in [from, to), both UTC; null means unbounded.</summary>
    Task<List<PointSum>> SumPointsAsync(int groupId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);

    Task<Week?> GetCurrentOrLastFinishedWeekReadOnlyAsync(int groupId, CancellationToken cancellationToken = default);

    Task<List<PointSum>> SumPointsForWeekAsync(int weekId, CancellationToken cancellationToken = default);

    Task<List<WeekPointSum>> SumPointsPerFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default);

    Task<List<WeekPassedDays>> CountPassedDaysPerFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Challenge days of started weeks that have begun by the given instant.</summary>
    Task<List<ChallengeWindow>> GetStartedChallengesAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Days each user completed: submitted and not (yet) failed.</summary>
    Task<List<CompletedDay>> GetCompletedDaysAsync(int groupId, CancellationToken cancellationToken = default);
}
