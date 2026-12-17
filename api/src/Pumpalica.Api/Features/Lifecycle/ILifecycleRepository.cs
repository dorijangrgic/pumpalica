using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Lifecycle;

public interface ILifecycleRepository
{
    /// <summary>Weeks with their group and challenges.</summary>
    Task<IReadOnlyList<Week>> GetWeeksAsync(IReadOnlyCollection<Domain.Enums.WeekStatus> statuses, CancellationToken cancellationToken = default);

    /// <summary>Submitted, not finalized submissions with votes and challenge → week → group.</summary>
    Task<IReadOnlyList<Submission>> GetUnfinalizedSubmissionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Upload tickets that were never confirmed and whose day has ended.</summary>
    /// <summary>Submissions whose day is over but that still hold an unconfirmed upload.</summary>
    Task<IReadOnlyList<Submission>> GetStaleUploadsAsync(DateTime utcNow, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Submission>> GetSubmissionsOfWeekAsync(int weekId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, int>> CountVotesByVoterAsync(int weekId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, int>> SumPointsByUserAsync(int weekId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GroupMember>> GetActiveMembersAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Active members with their user, tracked so reminder marks can be saved.</summary>
    Task<IReadOnlyList<GroupMember>> GetMembersForRemindersAsync(int groupId, CancellationToken cancellationToken = default);

    /// <summary>Users who already sent a video for the challenge.</summary>
    Task<IReadOnlySet<int>> GetSubmittedUserIdsAsync(int challengeId, CancellationToken cancellationToken = default);

    void AddPoints(IEnumerable<Point> points);

    void RemoveSubmission(Submission submission);
}
