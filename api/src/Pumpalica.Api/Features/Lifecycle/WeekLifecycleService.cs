using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Domain.Rules;

namespace Pumpalica.Api.Features.Lifecycle;

/// <summary>
/// Moves weeks and submissions forward in time: starts scheduled weeks, closes voting,
/// awards points and finishes weeks. Safe to run repeatedly.
/// </summary>
public interface IWeekLifecycleService
{
    Task RunAsync(CancellationToken cancellationToken);
}

internal sealed class WeekLifecycleService(
    ILifecycleRepository repository,
    IUnitOfWork unitOfWork,
    INotificationPublisher notifications,
    IOptions<GameRules> gameRules,
    TimeProvider timeProvider,
    IVideoStorage videoStorage,
    ILogger<WeekLifecycleService> logger) : IWeekLifecycleService
{
    private readonly GameRules _rules = gameRules.Value;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await StartDueWeeksAsync(cancellationToken);
        await RemoveStaleUploadsAsync(cancellationToken);
        await FinalizeSubmissionsAsync(cancellationToken);
        await FinishWeeksAsync(cancellationToken);
    }

    private async Task StartDueWeeksAsync(CancellationToken cancellationToken)
    {
        var scheduled = await repository.GetWeeksAsync([WeekStatus.Scheduled], cancellationToken);
        foreach (var week in scheduled.Where(w => UtcNow >= w.StartsAt))
        {
            week.Status = WeekStatus.Active;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            // No push at midnight: the first daily reminder (at each member's reminder time) announces the week.
            logger.LogInformation("Week {WeekId} of group {GroupId} started", week.Id, week.GroupId);
        }
    }

    /// <summary>
    /// Uploads that were never confirmed are dropped once their day is over, with any blob they left behind:
    /// a submission that never got a video is removed, one that has a video only loses the abandoned re-upload.
    /// </summary>
    private async Task RemoveStaleUploadsAsync(CancellationToken cancellationToken)
    {
        var stale = await repository.GetStaleUploadsAsync(UtcNow, cancellationToken);
        if (stale.Count == 0)
        {
            return;
        }

        var abandoned = stale.Select(s => s.PendingVideoId!.Value).ToList();
        foreach (var submission in stale)
        {
            if (submission.Status == SubmissionStatus.AwaitingUpload)
            {
                repository.RemoveSubmission(submission);
            }
            else
            {
                submission.PendingVideoId = null;
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var videoId in abandoned)
        {
            try
            {
                await videoStorage.DeleteAsync(videoId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Abandoned upload {VideoId} was not removed from storage", videoId);
            }
        }
    }

    private async Task FinalizeSubmissionsAsync(CancellationToken cancellationToken)
    {
        var submissions = await repository.GetUnfinalizedSubmissionsAsync(cancellationToken);
        foreach (var submission in submissions.Where(IsVotingClosed))
        {
            var verdict = SubmissionRules.FinalVerdict(
                submission.Votes.Count(v => v.IsPass),
                submission.Votes.Count(v => !v.IsPass),
                submission.AiVerdict);

            submission.FinalVerdict = verdict;
            submission.FinalizedAt = UtcNow;
            submission.Status = SubmissionStatus.Finalized;

            var points = verdict == Verdict.Pass
                ? PointsCalculator.ForPassedSubmission(submission, _rules.Scoring).ToList()
                : [];
            repository.AddPoints(points.Select(p => NewPoint(submission, p.Amount, p.Reason)));
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await notifications.PublishAsync(
                [submission.UserId],
                Notifications.SubmissionFinalized(submission.Challenge.Week.GroupId, submission.Id, submission.Challenge.Title, verdict == Verdict.Pass, points.Sum(p => p.Amount)),
                cancellationToken);
        }
    }

    private async Task FinishWeeksAsync(CancellationToken cancellationToken)
    {
        var active = await repository.GetWeeksAsync([WeekStatus.Active], cancellationToken);
        foreach (var week in active.Where(IsReadyToFinish))
        {
            var submissions = await repository.GetSubmissionsOfWeekAsync(week.Id, cancellationToken);
            if (submissions.Any(s => s.Status == SubmissionStatus.Submitted))
            {
                continue; // voting on the last day is still being closed
            }

            var passedDays = submissions
                .Where(s => s.FinalVerdict == Verdict.Pass)
                .GroupBy(s => s.UserId)
                .ToDictionary(g => g.Key, g => g.Count());

            AwardPerfectWeeks(week, passedDays);
            await AwardVotesAsync(week, cancellationToken);

            week.Status = WeekStatus.Finished;
            week.FinalizedAt = UtcNow;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Week {WeekId} of group {GroupId} finished", week.Id, week.GroupId);

            await NotifyWeekFinishedAsync(week, passedDays, cancellationToken);
        }
    }

    private void AwardPerfectWeeks(Week week, IReadOnlyDictionary<int, int> passedDays)
    {
        var perfect = passedDays
            .Where(p => PointsCalculator.IsPerfectWeek(p.Value))
            .Select(p => new Point
            {
                UserId = p.Key,
                GroupId = week.GroupId,
                WeekId = week.Id,
                EarnedAt = week.EndsAt,
                Amount = _rules.Scoring.PerfectWeekBonusPoints,
                Reason = PointReason.PerfectWeek,
                CreatedAt = UtcNow
            });
        repository.AddPoints(perfect);
    }

    private async Task AwardVotesAsync(Week week, CancellationToken cancellationToken)
    {
        var votes = await repository.CountVotesByVoterAsync(week.Id, cancellationToken);
        var votePoints = votes
            .Select(v => (UserId: v.Key, Amount: PointsCalculator.ForVotes(v.Value, _rules.Scoring)))
            .Where(v => v.Amount > 0)
            .Select(v => new Point
            {
                UserId = v.UserId,
                GroupId = week.GroupId,
                WeekId = week.Id,
                EarnedAt = week.EndsAt,
                Amount = v.Amount,
                Reason = PointReason.Vote,
                CreatedAt = UtcNow
            });
        repository.AddPoints(votePoints);
    }

    private async Task NotifyWeekFinishedAsync(Week week, IReadOnlyDictionary<int, int> passedDays, CancellationToken cancellationToken)
    {
        var points = await repository.SumPointsByUserAsync(week.Id, cancellationToken);
        var members = await repository.GetActiveMembersAsync(week.GroupId, cancellationToken);
        var usernames = members.ToDictionary(m => m.UserId, m => m.User.Username);

        var winners = WeekStandings
            .Rank(points.Select(p => new Standing(p.Key, p.Value, passedDays.GetValueOrDefault(p.Key))))
            .Where(s => s.IsWinner && usernames.ContainsKey(s.UserId))
            .Select(s => usernames[s.UserId])
            .ToList();

        await notifications.PublishAsync(usernames.Keys.ToList(), Notifications.WeekFinished(week.GroupId, week.Id, winners), cancellationToken);
    }

    private bool IsVotingClosed(Submission submission) =>
        UtcNow >= SubmissionRules.VotingClosesAt(submission.Challenge, _rules);

    private bool IsReadyToFinish(Week week) =>
        UtcNow >= SubmissionRules.WeekFinishesAt(week, _rules);

    private Point NewPoint(Submission submission, int amount, PointReason reason) => new()
    {
        UserId = submission.UserId,
        GroupId = submission.Challenge.Week.GroupId,
        WeekId = submission.Challenge.WeekId,
        SubmissionId = submission.Id,
        EarnedAt = submission.Challenge.StartsAt,
        Amount = amount,
        Reason = reason,
        CreatedAt = UtcNow
    };
}
