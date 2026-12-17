using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Weeks;

public interface IWeekRepository
{
    Task<Group?> GetGroupReadOnlyAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Week with its group, author and challenges.</summary>
    Task<Week?> GetWithChallengesAsync(int weekId, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetWithChallengesAsync"/>
    Task<Week?> GetWithChallengesReadOnlyAsync(int weekId, CancellationToken cancellationToken = default);

    /// <summary>Weeks of the group with their authors.</summary>
    Task<List<Week>> GetForGroupReadOnlyAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Active week of the group running at the given instant, with its challenges.</summary>
    Task<Week?> GetCurrentReadOnlyAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<List<Submission>> GetSubmissionsReadOnlyAsync(IReadOnlyCollection<int> challengeIds, CancellationToken cancellationToken = default);

    /// <summary>Active members with their users.</summary>
    Task<List<GroupMember>> GetActiveMembersReadOnlyAsync(int groupId, CancellationToken cancellationToken = default);

    Task<Dictionary<int, int>> SumPointsByUserAsync(int weekId, CancellationToken cancellationToken = default);

    Task<string?> GetUsernameAsync(int userId, CancellationToken cancellationToken = default);

    void Add(Week week);

    void RemoveChallenges(IEnumerable<Challenge> challenges);

    void Remove(Week week);
}
