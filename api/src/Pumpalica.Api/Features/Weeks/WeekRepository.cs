using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Weeks;

internal sealed class WeekRepository(PumpalicaDbContext db) : IWeekRepository
{
    public async Task<Result<Group>> GetGroupAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Set<Group>().SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken) is { } group
            ? group
            : CommonErrors.GroupNotFound;

    public async Task<Result<Week>> GetWithChallengesAsync(int weekId, CancellationToken cancellationToken = default) =>
        await db.Set<Week>()
            .AsTracking()
            .Include(w => w.Group)
            .Include(w => w.CreatedBy)
            .Include(w => w.Challenges)
            .SingleOrDefaultAsync(w => w.Id == weekId, cancellationToken) is { } week
            ? week
            : WeekErrors.NotFound;

    public async Task<IReadOnlyList<Week>> GetForGroupAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Set<Week>()
            .Include(w => w.CreatedBy)
            .Where(w => w.GroupId == groupId)
            .ToListAsync(cancellationToken);

    public Task<Week?> GetCurrentAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.Set<Week>()
            .Include(w => w.Challenges)
            .Where(w => w.GroupId == groupId && w.Status == WeekStatus.Active && w.StartsAt <= utcNow && utcNow < w.EndsAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Submission>> GetSubmissionsAsync(IReadOnlyCollection<int> challengeIds, CancellationToken cancellationToken = default) =>
        await db.Set<Submission>()
            .Where(s => challengeIds.Contains(s.ChallengeId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GroupMember>> GetActiveMembersAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Set<GroupMember>()
            .Include(m => m.User)
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> SumPointsByUserAsync(int weekId, CancellationToken cancellationToken = default) =>
        await db.Set<Point>()
            .Where(p => p.WeekId == weekId)
            .GroupBy(p => p.UserId)
            .Select(g => new { UserId = g.Key, Points = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(p => p.UserId, p => p.Points, cancellationToken);

    public async Task<string> GetUsernameAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Set<User>().Where(u => u.Id == userId).Select(u => u.Username).SingleOrDefaultAsync(cancellationToken) ?? "?";

    public void Add(Week week) => db.Set<Week>().Add(week);

    public void RemoveChallenges(IEnumerable<Challenge> challenges) => db.Set<Challenge>().RemoveRange(challenges);

    public void Remove(Week week) => db.Set<Week>().Remove(week);
}
