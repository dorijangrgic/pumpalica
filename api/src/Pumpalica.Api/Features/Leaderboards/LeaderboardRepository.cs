using Microsoft.EntityFrameworkCore;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Features.Leaderboards.Shared;
using Pumpalica.Api.Infrastructure.Persistence;

namespace Pumpalica.Api.Features.Leaderboards;

internal sealed class LeaderboardRepository(PumpalicaDbContext db) : ILeaderboardRepository
{
    public Task<Group?> GetGroupReadOnlyAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<Group>().SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);

    public Task<List<GroupMember>> GetActiveMembersReadOnlyAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<GroupMember>()
            .Include(m => m.User)
            .Where(m => m.GroupId == groupId && m.LeftAt == null)
            .ToListAsync(cancellationToken);

    public Task<List<PointSum>> SumPointsAsync(int groupId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
    {
        var points = db.Set<Point>().Where(p => p.GroupId == groupId);
        if (from is { } start)
        {
            points = points.Where(p => p.EarnedAt >= start);
        }

        if (to is { } end)
        {
            points = points.Where(p => p.EarnedAt < end);
        }

        return points
            .GroupBy(p => p.UserId)
            .Select(g => new PointSum(g.Key, g.Sum(p => p.Amount)))
            .ToListAsync(cancellationToken);
    }

    public Task<Week?> GetCurrentOrLastFinishedWeekReadOnlyAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<Week>()
            .Where(w => w.GroupId == groupId && (w.Status == WeekStatus.Active || w.Status == WeekStatus.Finished))
            .OrderByDescending(w => w.StartsAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<PointSum>> SumPointsForWeekAsync(int weekId, CancellationToken cancellationToken = default) =>
        db.Set<Point>()
            .Where(p => p.WeekId == weekId)
            .GroupBy(p => p.UserId)
            .Select(g => new PointSum(g.Key, g.Sum(p => p.Amount)))
            .ToListAsync(cancellationToken);

    public Task<List<WeekPointSum>> SumPointsPerFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<Point>()
            .Where(p => p.GroupId == groupId
                && db.Set<Week>().Any(w => w.Id == p.WeekId && w.Status == WeekStatus.Finished))
            .GroupBy(p => new { p.WeekId, p.UserId })
            .Select(g => new WeekPointSum(g.Key.WeekId, g.Key.UserId, g.Sum(p => p.Amount)))
            .ToListAsync(cancellationToken);

    public Task<List<WeekPassedDays>> CountPassedDaysPerFinishedWeekAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<Submission>()
            .Where(s => s.Challenge.Week.GroupId == groupId
                && s.Challenge.Week.Status == WeekStatus.Finished
                && s.FinalVerdict == Verdict.Pass)
            .GroupBy(s => new { s.Challenge.WeekId, s.UserId })
            .Select(g => new WeekPassedDays(g.Key.WeekId, g.Key.UserId, g.Count()))
            .ToListAsync(cancellationToken);

    public Task<List<ChallengeWindow>> GetStartedChallengesAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        db.Set<Challenge>()
            .Where(c => c.Week.GroupId == groupId
                && (c.Week.Status == WeekStatus.Active || c.Week.Status == WeekStatus.Finished)
                && c.StartsAt <= utcNow)
            .Select(c => new ChallengeWindow(c.Id, c.StartsAt, c.EndsAt))
            .ToListAsync(cancellationToken);

    public Task<List<CompletedDay>> GetCompletedDaysAsync(int groupId, CancellationToken cancellationToken = default) =>
        db.Set<Submission>()
            .Where(s => s.Challenge.Week.GroupId == groupId
                && s.Status != SubmissionStatus.AwaitingUpload
                && s.FinalVerdict != Verdict.Fail)
            .Select(s => new CompletedDay(s.UserId, s.ChallengeId))
            .ToListAsync(cancellationToken);
}
