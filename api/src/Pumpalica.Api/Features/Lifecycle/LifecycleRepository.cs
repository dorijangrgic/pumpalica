using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Lifecycle;

internal sealed class LifecycleRepository(PumpalicaDbContext db) : ILifecycleRepository
{
    public Task<List<Week>> GetWeeksAsync(IReadOnlyCollection<WeekStatus> statuses, CancellationToken cancellationToken = default) =>
        db.Set<Week>()
            .AsTracking()
            .Include(w => w.Group)
            .Include(w => w.Challenges)
            .Where(w => statuses.Contains(w.Status))
            .ToListAsync(cancellationToken);

    public Task<List<Submission>> GetUnfinalizedSubmissionsAsync(CancellationToken cancellationToken = default) =>
        db.Set<Submission>()
            .AsTracking()
            .Include(s => s.Votes)
            .Include(s => s.Challenge).ThenInclude(c => c.Week).ThenInclude(w => w.Group)
            .Where(s => s.Status == SubmissionStatus.Submitted)
            .ToListAsync(cancellationToken);

    public Task<List<Submission>> GetStaleUploadsAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.Set<Submission>()
            .AsTracking()
            .Where(s => s.PendingVideoId != null && s.Challenge.EndsAt <= utcNow)
            .ToListAsync(cancellationToken);

    public Task<List<Submission>> GetSubmissionsOfWeekReadOnlyAsync(int weekId, CancellationToken cancellationToken = default) =>
        db.Set<Submission>()
            .Where(s => s.Challenge.WeekId == weekId)
            .ToListAsync(cancellationToken);

    public Task<Dictionary<int, int>> CountVotesByVoterAsync(int weekId, CancellationToken cancellationToken = default) =>
        db.Set<Vote>()
            .Where(v => v.Submission.Challenge.WeekId == weekId)
            .GroupBy(v => v.VoterId)
            .Select(g => new { VoterId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(v => v.VoterId, v => v.Count, cancellationToken);

    public Task<Dictionary<int, int>> SumPointsByUserAsync(int weekId, CancellationToken cancellationToken = default) =>
        db.Set<Point>()
            .Where(p => p.WeekId == weekId)
            .GroupBy(p => p.UserId)
            .Select(g => new { UserId = g.Key, Points = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(p => p.UserId, p => p.Points, cancellationToken);

    public Task<List<GroupMember>> GetActiveMembersReadOnlyAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<GroupMember>()
            .Include(m => m.User)
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public Task<List<GroupMember>> GetMembersForRemindersAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<GroupMember>()
            .AsTracking()
            .Include(m => m.User)
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public Task<HashSet<int>> GetSubmittedUserIdsAsync(int challengeId, CancellationToken cancellationToken = default) =>
        db.Set<Submission>()
            .Where(s => s.ChallengeId == challengeId && s.Status != SubmissionStatus.AwaitingUpload)
            .Select(s => s.UserId)
            .ToHashSetAsync(cancellationToken);

    public void AddPoints(IEnumerable<Point> points) => db.Set<Point>().AddRange(points);

    public void RemoveSubmission(Submission submission) => db.Set<Submission>().Remove(submission);
}
