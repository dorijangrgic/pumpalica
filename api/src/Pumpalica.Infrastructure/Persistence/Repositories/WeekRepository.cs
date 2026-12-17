using Pumpalica.Application.Common;
using Pumpalica.Application.Features.Weeks;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;
using Pumpalica.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Pumpalica.Infrastructure.Persistence.Repositories;

internal sealed class WeekRepository(PumpalicaDbContext db) : IWeekRepository
{
    public async Task<Result<Group>> GetGroupAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Groups.FindAsync([groupId], cancellationToken) is { } group
            ? group
            : CommonErrors.GroupNotFound;

    public async Task<Result<Week>> GetWithChallengesAsync(int weekId, CancellationToken cancellationToken = default) =>
        await db.Weeks
            .Include(w => w.Group)
            .Include(w => w.CreatedBy)
            .Include(w => w.Challenges)
            .SingleOrDefaultAsync(w => w.Id == weekId, cancellationToken) is { } week
            ? week
            : WeekErrors.NotFound;

    public async Task<IReadOnlyList<Week>> GetForGroupAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Weeks
            .Include(w => w.CreatedBy)
            .Where(w => w.GroupId == groupId)
            .ToListAsync(cancellationToken);

    public Task<Week?> GetCurrentAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.Weeks
            .Include(w => w.Challenges)
            .Where(w => w.GroupId == groupId && w.Status == WeekStatus.Active && w.StartsAt <= utcNow && utcNow < w.EndsAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Submission>> GetSubmissionsAsync(IReadOnlyCollection<int> challengeIds, CancellationToken cancellationToken = default) =>
        await db.Submissions
            .AsNoTracking()
            .Where(s => challengeIds.Contains(s.ChallengeId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GroupMember>> GetActiveMembersAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.GroupMembers
            .AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> SumPointsByUserAsync(int weekId, CancellationToken cancellationToken = default) =>
        await db.Points
            .Where(p => p.WeekId == weekId)
            .GroupBy(p => p.UserId)
            .Select(g => new { UserId = g.Key, Points = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(p => p.UserId, p => p.Points, cancellationToken);

    public async Task<string> GetNicknameAsync(int userId, CancellationToken cancellationToken = default) =>
        await db.Users.Where(u => u.Id == userId).Select(u => u.Nickname).SingleOrDefaultAsync(cancellationToken) ?? "?";

    public void Add(Week week) => db.Weeks.Add(week);

    public void RemoveChallenges(IEnumerable<Challenge> challenges) => db.Challenges.RemoveRange(challenges);

    public void Remove(Week week) => db.Weeks.Remove(week);
}
