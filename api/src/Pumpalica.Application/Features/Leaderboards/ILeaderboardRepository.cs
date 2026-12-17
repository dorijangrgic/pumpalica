using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;

namespace Pumpalica.Application.Features.Leaderboards;

public sealed record PointSum(int UserId, int Points);

public sealed record WeekPointSum(int WeekId, int UserId, int Points);

public sealed record WeekPassedDays(int WeekId, int UserId, int PassedDays);

public sealed record CompletedDay(int UserId, int ChallengeId);

public sealed record ChallengeWindow(int ChallengeId, DateTime StartsAt, DateTime EndsAt);

public interface ILeaderboardRepository
{
    Task<Result<Group>> GetGroupAsync(int groupId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GroupMember>> GetActiveMembersAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Points earned in [from, to), both UTC; null means unbounded.</summary>
    Task<IReadOnlyList<PointSum>> SumPointsAsync(int groupId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);

    Task<Week?> GetCurrentOrLastFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PointSum>> SumPointsForWeekAsync(int weekId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WeekPointSum>> SumPointsPerFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WeekPassedDays>> CountPassedDaysPerFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Challenge days of started weeks that have begun by the given instant.</summary>
    Task<IReadOnlyList<ChallengeWindow>> GetStartedChallengesAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Days each user completed: submitted and not (yet) failed.</summary>
    Task<IReadOnlyList<CompletedDay>> GetCompletedDaysAsync(int groupId, CancellationToken cancellationToken = default);
}
