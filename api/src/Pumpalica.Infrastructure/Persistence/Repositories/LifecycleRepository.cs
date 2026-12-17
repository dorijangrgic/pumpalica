using Pumpalica.Application.Features.Lifecycle;
using Pumpalica.Domain.Entities;
using Pumpalica.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Pumpalica.Infrastructure.Persistence.Repositories;

internal sealed class LifecycleRepository(PumpalicaDbContext db) : ILifecycleRepository
{
    public async Task<IReadOnlyList<Week>> GetWeeksAsync(IReadOnlyCollection<WeekStatus> statuses, CancellationToken cancellationToken = default) =>
        await db.Weeks
            .Include(w => w.Group)
            .Include(w => w.Challenges)
            .Where(w => statuses.Contains(w.Status))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Submission>> GetUnfinalizedSubmissionsAsync(CancellationToken cancellationToken = default) =>
        await db.Submissions
            .Include(s => s.Votes)
            .Include(s => s.Challenge).ThenInclude(c => c.Week).ThenInclude(w => w.Group)
            .Where(s => s.Status == SubmissionStatus.Submitted)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Submission>> GetStaleUploadsAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
        await db.Submissions
            .Where(s => s.Status == SubmissionStatus.AwaitingUpload && s.Challenge.EndsAt <= utcNow)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Submission>> GetSubmissionsOfWeekAsync(int weekId, CancellationToken cancellationToken = default) =>
        await db.Submissions
            .AsNoTracking()
            .Where(s => s.Challenge.WeekId == weekId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> CountVotesByVoterAsync(int weekId, CancellationToken cancellationToken = default) =>
        await db.Votes
            .Where(v => v.Submission.Challenge.WeekId == weekId)
            .GroupBy(v => v.VoterId)
            .Select(g => new { VoterId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(v => v.VoterId, v => v.Count, cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> SumPointsByUserAsync(int weekId, CancellationToken cancellationToken = default) =>
        await db.Points
            .Where(p => p.WeekId == weekId)
            .GroupBy(p => p.UserId)
            .Select(g => new { UserId = g.Key, Points = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(p => p.UserId, p => p.Points, cancellationToken);

    public async Task<IReadOnlyList<GroupMember>> GetActiveMembersAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.GroupMembers
            .AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public void AddPoints(IEnumerable<Point> points) => db.Points.AddRange(points);

    public void RemoveSubmission(Submission submission) => db.Submissions.Remove(submission);
}
