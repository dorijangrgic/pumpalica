using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Weeks;

public interface IWeekRepository
{
    Task<Result<Group>> GetGroupAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Week with its group, author and challenges.</summary>
    Task<Result<Week>> GetWithChallengesAsync(int weekId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Week>> GetForGroupAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Active week of the group running at the given instant.</summary>
    Task<Week?> GetCurrentAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Submission>> GetSubmissionsAsync(IReadOnlyCollection<int> challengeIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GroupMember>> GetActiveMembersAsync(int groupId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, int>> SumPointsByUserAsync(int weekId, CancellationToken cancellationToken = default);

    Task<string> GetUsernameAsync(int userId, CancellationToken cancellationToken = default);

    void Add(Week week);

    void RemoveChallenges(IEnumerable<Challenge> challenges);

    void Remove(Week week);
}
