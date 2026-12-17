using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Lifecycle;

public interface ILifecycleRepository
{
    /// <summary>Weeks with their group and challenges.</summary>
    Task<List<Week>> GetWeeksAsync(IReadOnlyCollection<WeekStatus> statuses, CancellationToken cancellationToken = default);

    /// <summary>Submitted, not finalized submissions with votes and challenge → week → group.</summary>
    Task<List<Submission>> GetUnfinalizedSubmissionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Submissions whose day is over but that still hold an unconfirmed upload.</summary>
    Task<List<Submission>> GetStaleUploadsAsync(DateTime utcNow, CancellationToken cancellationToken = default);

    Task<List<Submission>> GetSubmissionsOfWeekReadOnlyAsync(int weekId, CancellationToken cancellationToken = default);

    Task<Dictionary<int, int>> CountVotesByVoterAsync(int weekId, CancellationToken cancellationToken = default);

    Task<Dictionary<int, int>> SumPointsByUserAsync(int weekId, CancellationToken cancellationToken = default);

    Task<List<GroupMember>> GetActiveMembersReadOnlyAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Active members with their user, tracked so reminder marks can be saved.</summary>
    Task<List<GroupMember>> GetMembersForRemindersAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Users who already sent a video for the challenge.</summary>
    Task<HashSet<int>> GetSubmittedUserIdsAsync(int challengeId, CancellationToken cancellationToken = default);

    void AddPoints(IEnumerable<Point> points);

    void RemoveSubmission(Submission submission);
}
