using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Weeks;

internal sealed class WeekRepository(PumpalicaDbContext db) : IWeekRepository
{
    public Task<Group?> GetGroupReadOnlyAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<Group>().SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);

    public Task<Week?> GetWithChallengesAsync(int weekId, CancellationToken cancellationToken = default) =>
        WithChallenges().AsTracking().SingleOrDefaultAsync(w => w.Id == weekId, cancellationToken);

    public Task<Week?> GetWithChallengesReadOnlyAsync(int weekId, CancellationToken cancellationToken = default) =>
        WithChallenges().SingleOrDefaultAsync(w => w.Id == weekId, cancellationToken);

    public Task<List<Week>> GetForGroupReadOnlyAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<Week>()
            .Include(w => w.CreatedBy)
            .Where(w => w.GroupId == groupId)
            .ToListAsync(cancellationToken);

    public Task<Week?> GetCurrentReadOnlyAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.Set<Week>()
            .Include(w => w.Challenges)
            .Where(w => w.GroupId == groupId && w.Status == WeekStatus.Active && w.StartsAt <= utcNow && utcNow < w.EndsAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<Submission>> GetSubmissionsReadOnlyAsync(IReadOnlyCollection<int> challengeIds, CancellationToken cancellationToken = default) =>
        db.Set<Submission>()
            .Where(s => challengeIds.Contains(s.ChallengeId))
            .ToListAsync(cancellationToken);

    public Task<List<GroupMember>> GetActiveMembersReadOnlyAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<GroupMember>()
            .Include(m => m.User)
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public Task<Dictionary<int, int>> SumPointsByUserAsync(int weekId, CancellationToken cancellationToken = default) =>
        db.Set<Point>()
            .Where(p => p.WeekId == weekId)
            .GroupBy(p => p.UserId)
            .Select(g => new { UserId = g.Key, Points = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(p => p.UserId, p => p.Points, cancellationToken);

    public Task<string?> GetUsernameAsync(int userId, CancellationToken cancellationToken = default) =>
        db.Set<User>().Where(u => u.Id == userId).Select(u => u.Username).SingleOrDefaultAsync(cancellationToken);

    public void Add(Week week) => db.Set<Week>().Add(week);

    public void RemoveChallenges(IEnumerable<Challenge> challenges) => db.Set<Challenge>().RemoveRange(challenges);

    public void Remove(Week week) => db.Set<Week>().Remove(week);

    private IQueryable<Week> WithChallenges() =>
        db.Set<Week>()
            .Include(w => w.Group)
            .Include(w => w.CreatedBy)
            .Include(w => w.Challenges);
}
