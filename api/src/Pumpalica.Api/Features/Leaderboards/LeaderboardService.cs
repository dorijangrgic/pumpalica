using Pumpalica.Api.Application.Identity;
using Pumpalica.Api.Application.Memberships;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Domain.Rules;
using Pumpalica.Api.Features.Leaderboards.Get;
using Pumpalica.Api.Features.Leaderboards.Shared;

namespace Pumpalica.Api.Features.Leaderboards;

internal sealed class LeaderboardService(
    ILeaderboardRepository repository,
    IMembershipRepository memberships,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ILeaderboardService
{
    public async Task<Result<LeaderboardResponse>> GetAsync(int groupId, LeaderboardPeriod period, CancellationToken cancellationToken)
    {
        var group = await repository.GetGroupReadOnlyAsync(groupId, cancellationToken);
        if (group is null)
        {
            return MembershipErrors.GroupNotFound;
        }

        if (await memberships.GetActiveReadOnlyAsync(groupId, currentUser.Id, cancellationToken) is null)
        {
            return MembershipErrors.NotGroupMember;
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var (from, to, points) = await GetPointsAsync(group, period, utcNow, cancellationToken);
        var members = await repository.GetActiveMembersReadOnlyAsync(groupId, cancellationToken);
        var weeksWon = await CountWeeksWonAsync(groupId, cancellationToken);
        var streaks = await CalculateStreaksAsync(groupId, utcNow, cancellationToken);
        var pointsByUser = points.ToDictionary(p => p.UserId, p => p.Points);

        var entries = members
            .Select(m => new
            {
                m.UserId,
                m.User.Username,
                Points = pointsByUser.GetValueOrDefault(m.UserId)
            })
            .OrderByDescending(e => e.Points)
            .ThenBy(e => e.Username)
            .ToList();

        var ranked = new List<LeaderboardEntryResponse>(entries.Count);
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var rank = i > 0 && entry.Points == entries[i - 1].Points ? ranked[i - 1].Rank : i + 1;
            ranked.Add(new LeaderboardEntryResponse(
                rank,
                entry.UserId,
                entry.Username,
                entry.Points,
                weeksWon.GetValueOrDefault(entry.UserId),
                streaks.GetValueOrDefault(entry.UserId)));
        }

        return new LeaderboardResponse(period, from, to, ranked);
    }

    private async Task<(DateTime? From, DateTime? To, IReadOnlyList<PointSum> Points)> GetPointsAsync(
        Group group, LeaderboardPeriod period, DateTime utcNow, CancellationToken cancellationToken)
    {
        switch (period)
        {
            case LeaderboardPeriod.Week:
                var week = await repository.GetCurrentOrLastFinishedWeekReadOnlyAsync(group.Id, cancellationToken);
                return week is null
                    ? (null, null, [])
                    : (week.StartsAt, week.EndsAt, await repository.SumPointsForWeekAsync(week.Id, cancellationToken));

            case LeaderboardPeriod.Month:
                // The calendar month of the group's time zone, as a UTC range.
                var today = TimeZones.LocalDate(utcNow, group.TimeZone);
                var firstDay = new DateOnly(today.Year, today.Month, 1);
                var from = TimeZones.StartOfDayUtc(firstDay, group.TimeZone);
                var to = TimeZones.StartOfDayUtc(firstDay.AddMonths(1), group.TimeZone);
                return (from, to, await repository.SumPointsAsync(group.Id, from, to, cancellationToken));

            default:
                return (null, null, await repository.SumPointsAsync(group.Id, null, null, cancellationToken));
        }
    }

    private async Task<Dictionary<int, int>> CountWeeksWonAsync(int groupId, CancellationToken cancellationToken)
    {
        var weekPoints = await repository.SumPointsPerFinishedWeekAsync(groupId, cancellationToken);
        var passedDays = (await repository.CountPassedDaysPerFinishedWeekAsync(groupId, cancellationToken))
            .ToDictionary(p => (p.WeekId, p.UserId), p => p.PassedDays);

        return weekPoints
            .GroupBy(p => p.WeekId)
            .SelectMany(week => WeekStandings
                .Rank(week.Select(p => new Standing(p.UserId, p.Points, passedDays.GetValueOrDefault((week.Key, p.UserId)))))
                .Where(s => s.IsWinner)
                .Select(s => s.UserId))
            .GroupBy(winnerId => winnerId)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    /// <summary>
    /// Consecutive challenge days completed, counted back from the most recent one.
    /// Today does not break the streak while it can still be completed.
    /// </summary>
    private async Task<Dictionary<int, int>> CalculateStreaksAsync(int groupId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var challenges = (await repository.GetStartedChallengesAsync(groupId, utcNow, cancellationToken))
            .OrderByDescending(c => c.StartsAt)
            .ToList();
        var completed = (await repository.GetCompletedDaysAsync(groupId, cancellationToken))
            .GroupBy(d => d.UserId)
            .ToDictionary(g => g.Key, g => g.Select(d => d.ChallengeId).ToHashSet());

        var streaks = new Dictionary<int, int>();
        foreach (var (userId, doneChallengeIds) in completed)
        {
            var streak = 0;
            foreach (var challenge in challenges)
            {
                if (doneChallengeIds.Contains(challenge.ChallengeId))
                {
                    streak++;
                }
                else if (utcNow >= challenge.EndsAt)
                {
                    break;
                }
            }

            streaks[userId] = streak;
        }

        return streaks;
    }
}
