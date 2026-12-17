using Pumpalica.Application.Common;
using Pumpalica.Application.Features.Leaderboards;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;
using Pumpalica.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Pumpalica.Infrastructure.Persistence.Repositories;

internal sealed class LeaderboardRepository(PumpalicaDbContext db) : ILeaderboardRepository
{
    public async Task<Result<Group>> GetGroupAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Groups.AsNoTracking().SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken) is { } group
            ? group
            : CommonErrors.GroupNotFound;

    public async Task<IReadOnlyList<GroupMember>> GetActiveMembersAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.GroupMembers
            .AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PointSum>> SumPointsAsync(int groupId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
    {
        var points = db.Points.Where(p => p.GroupId == groupId);
        if (from is { } start)
        {
            points = points.Where(p => p.EarnedAt >= start);
        }

        if (to is { } end)
        {
            points = points.Where(p => p.EarnedAt < end);
        }

        return await points
            .GroupBy(p => p.UserId)
            .Select(g => new PointSum(g.Key, g.Sum(p => p.Amount)))
            .ToListAsync(cancellationToken);
    }

    public Task<Week?> GetCurrentOrLastFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Weeks
            .AsNoTracking()
            .Where(w => w.GroupId == groupId && (w.Status == WeekStatus.Active || w.Status == WeekStatus.Finished))
            .OrderByDescending(w => w.StartsAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PointSum>> SumPointsForWeekAsync(int weekId, CancellationToken cancellationToken = default) =>
        await db.Points
            .Where(p => p.WeekId == weekId)
            .GroupBy(p => p.UserId)
            .Select(g => new PointSum(g.Key, g.Sum(p => p.Amount)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WeekPointSum>> SumPointsPerFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Points
            .Where(p => p.GroupId == groupId
                && db.Weeks.Any(w => w.Id == p.WeekId && w.Status == WeekStatus.Finished))
            .GroupBy(p => new { p.WeekId, p.UserId })
            .Select(g => new WeekPointSum(g.Key.WeekId, g.Key.UserId, g.Sum(p => p.Amount)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WeekPassedDays>> CountPassedDaysPerFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Submissions
            .Where(s => s.Challenge.Week.GroupId == groupId
                && s.Challenge.Week.Status == WeekStatus.Finished
                && s.FinalVerdict == Verdict.Pass)
            .GroupBy(s => new { s.Challenge.WeekId, s.UserId })
            .Select(g => new WeekPassedDays(g.Key.WeekId, g.Key.UserId, g.Count()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ChallengeWindow>> GetStartedChallengesAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        await db.Challenges
            .Where(c => c.Week.GroupId == groupId
                && (c.Week.Status == WeekStatus.Active || c.Week.Status == WeekStatus.Finished)
                && c.StartsAt <= utcNow)
            .Select(c => new ChallengeWindow(c.Id, c.StartsAt, c.EndsAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CompletedDay>> GetCompletedDaysAsync(int groupId, CancellationToken cancellationToken = default) =>
        await db.Submissions
            .Where(s => s.Challenge.Week.GroupId == groupId
                && s.Status != SubmissionStatus.AwaitingUpload
                && s.FinalVerdict != Verdict.Fail)
            .Select(s => new CompletedDay(s.UserId, s.ChallengeId))
            .ToListAsync(cancellationToken);
}
