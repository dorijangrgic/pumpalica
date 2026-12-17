using Pumpalica.Application.Abstractions;
using Pumpalica.Application.Common;
using Pumpalica.Domain.Common;
using Pumpalica.Domain.Entities;
using Pumpalica.Domain.Enums;
using Pumpalica.Domain.Rules;

namespace Pumpalica.Application.Features.Weeks;

public interface IWeekService
{
    Task<Result<WeekDetailsResponse>> CreateAsync(int userId, int groupId, SaveWeekRequest request, CancellationToken cancellationToken);
    Task<Result<WeekDetailsResponse>> UpdateAsync(int userId, int weekId, SaveWeekRequest request, CancellationToken cancellationToken);
    Task<Result<WeekDetailsResponse>> PublishAsync(int userId, int weekId, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(int userId, int weekId, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<WeekSummaryResponse>>> GetForGroupAsync(int userId, int groupId, CancellationToken cancellationToken);
    Task<Result<WeekDetailsResponse>> GetAsync(int userId, int weekId, CancellationToken cancellationToken);
    Task<Result<TodayResponse>> GetTodayAsync(int userId, int groupId, CancellationToken cancellationToken);
    Task<Result<WeekResultsResponse>> GetResultsAsync(int userId, int weekId, CancellationToken cancellationToken);
}

internal sealed class WeekService(
    IWeekRepository repository,
    IMembershipRepository memberships,
    IUnitOfWork unitOfWork,
    INotificationPublisher notifications,
    TimeProvider timeProvider) : IWeekService
{
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<WeekDetailsResponse>> CreateAsync(int userId, int groupId, SaveWeekRequest request, CancellationToken cancellationToken)
    {
        var groupResult = await repository.GetGroupAsync(groupId, cancellationToken);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        if (await memberships.GetActiveAsync(groupId, userId, cancellationToken) is null)
        {
            return CommonErrors.NotGroupMember;
        }

        var week = new Week
        {
            GroupId = groupId,
            CreatedById = userId,
            Status = WeekStatus.Draft,
            CreatedAt = UtcNow
        };
        week.Schedule(request.StartDate, groupResult.Value.TimeZone, BuildChallenges(request));
        if (!StartsInFuture(week))
        {
            return WeekErrors.StartMustBeInFuture;
        }

        repository.Add(week);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(userId, week.Id, cancellationToken);
    }

    public async Task<Result<WeekDetailsResponse>> UpdateAsync(int userId, int weekId, SaveWeekRequest request, CancellationToken cancellationToken)
    {
        var weekResult = await GetEditableWeekAsync(userId, weekId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        var week = weekResult.Value;
        repository.RemoveChallenges(week.Challenges);
        week.Schedule(request.StartDate, week.Group.TimeZone, BuildChallenges(request));
        if (!StartsInFuture(week))
        {
            return WeekErrors.StartMustBeInFuture;
        }

        if (week.Status == WeekStatus.Scheduled)
        {
            var overlap = await CheckCanScheduleAsync(week, cancellationToken);
            if (overlap.IsFailure)
            {
                return overlap.Error;
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(userId, week.Id, cancellationToken);
    }

    public async Task<Result<WeekDetailsResponse>> PublishAsync(int userId, int weekId, CancellationToken cancellationToken)
    {
        var weekResult = await GetEditableWeekAsync(userId, weekId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        var week = weekResult.Value;
        if (week.Status != WeekStatus.Draft)
        {
            return WeekErrors.NotDraft;
        }

        if (!StartsInFuture(week))
        {
            return WeekErrors.StartMustBeInFuture;
        }

        var canSchedule = await CheckCanScheduleAsync(week, cancellationToken);
        if (canSchedule.IsFailure)
        {
            return canSchedule.Error;
        }

        week.Status = WeekStatus.Scheduled;
        week.PublishedAt = UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var recipients = (await memberships.GetActiveMemberIdsAsync(week.GroupId, cancellationToken)).Where(id => id != userId).ToList();
        await notifications.PublishAsync(
            recipients,
            Notifications.WeekScheduled(week.GroupId, week.Id, week.CreatedBy.Nickname, TimeZones.LocalDate(week.StartsAt, week.Group.TimeZone)),
            cancellationToken);

        return await GetAsync(userId, week.Id, cancellationToken);
    }

    public async Task<Result> DeleteAsync(int userId, int weekId, CancellationToken cancellationToken)
    {
        var weekResult = await GetEditableWeekAsync(userId, weekId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        repository.Remove(weekResult.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<WeekSummaryResponse>>> GetForGroupAsync(int userId, int groupId, CancellationToken cancellationToken)
    {
        if (await memberships.GetActiveAsync(groupId, userId, cancellationToken) is null)
        {
            return CommonErrors.NotGroupMember;
        }

        var weeks = await repository.GetForGroupAsync(groupId, cancellationToken);
        IReadOnlyList<WeekSummaryResponse> response = weeks
            .Where(w => IsVisibleTo(w, userId))
            .OrderByDescending(w => w.StartsAt)
            .Select(w => new WeekSummaryResponse(w.Id, w.StartsAt, w.EndsAt, w.Status, w.CreatedById, w.CreatedBy.Nickname))
            .ToList();
        return Result.Success(response);
    }

    public async Task<Result<WeekDetailsResponse>> GetAsync(int userId, int weekId, CancellationToken cancellationToken)
    {
        var weekResult = await GetVisibleWeekAsync(userId, weekId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        var week = weekResult.Value;
        var mySubmissions = await GetSubmissionsByChallengeAsync(week.Challenges, userId, cancellationToken);
        return ToDetails(week, mySubmissions);
    }

    public async Task<Result<TodayResponse>> GetTodayAsync(int userId, int groupId, CancellationToken cancellationToken)
    {
        var groupResult = await repository.GetGroupAsync(groupId, cancellationToken);
        if (groupResult.IsFailure)
        {
            return groupResult.Error;
        }

        if (await memberships.GetActiveAsync(groupId, userId, cancellationToken) is null)
        {
            return CommonErrors.NotGroupMember;
        }

        var members = await repository.GetActiveMembersAsync(groupId, cancellationToken);
        var week = await repository.GetCurrentAsync(groupId, UtcNow, cancellationToken);
        var challenge = week?.ChallengeAt(UtcNow);
        if (week is null || challenge is null)
        {
            var idle = members.Select(m => new MemberTodayResponse(m.UserId, m.User.Nickname, false)).ToList();
            return new TodayResponse(null, week?.Id, null, null, idle);
        }

        var submissions = await repository.GetSubmissionsAsync([challenge.Id], cancellationToken);
        var doneUserIds = submissions.Where(s => s.Status != SubmissionStatus.AwaitingUpload).Select(s => s.UserId).ToHashSet();
        var mine = submissions.SingleOrDefault(s => s.UserId == userId);

        var memberStatus = members
            .Select(m => new MemberTodayResponse(m.UserId, m.User.Nickname, doneUserIds.Contains(m.UserId)))
            .OrderByDescending(m => m.DoneToday)
            .ThenBy(m => m.Nickname)
            .ToList();

        return new TodayResponse(challenge.EndsAt, week.Id, challenge.DayIndex + 1, ToChallenge(challenge, mine), memberStatus);
    }

    public async Task<Result<WeekResultsResponse>> GetResultsAsync(int userId, int weekId, CancellationToken cancellationToken)
    {
        var weekResult = await GetVisibleWeekAsync(userId, weekId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        var week = weekResult.Value;
        var points = await repository.SumPointsByUserAsync(week.Id, cancellationToken);
        var submissions = await repository.GetSubmissionsAsync(week.Challenges.Select(c => c.Id).ToList(), cancellationToken);
        var passedDays = submissions
            .Where(s => s.FinalVerdict == Verdict.Pass)
            .GroupBy(s => s.UserId)
            .ToDictionary(g => g.Key, g => g.Count());
        var members = await repository.GetActiveMembersAsync(week.GroupId, cancellationToken);
        var nicknames = members.ToDictionary(m => m.UserId, m => m.User.Nickname);

        // Members who left still appear if they scored points this week.
        foreach (var userWithPoints in points.Keys.Where(id => !nicknames.ContainsKey(id)))
        {
            nicknames[userWithPoints] = await repository.GetNicknameAsync(userWithPoints, cancellationToken);
        }

        var ranked = WeekStandings.Rank(nicknames.Keys.Select(id =>
            new Standing(id, points.GetValueOrDefault(id), passedDays.GetValueOrDefault(id))));
        var isFinished = week.Status == WeekStatus.Finished;

        var standings = ranked
            .Select(r => new WeekStandingResponse(r.UserId, nicknames[r.UserId], r.Points, r.PassedDays, r.Rank, isFinished && r.IsWinner))
            .ToList();
        return new WeekResultsResponse(week.Id, week.Status, standings);
    }

    private async Task<Result<Week>> GetVisibleWeekAsync(int userId, int weekId, CancellationToken cancellationToken)
    {
        var weekResult = await repository.GetWithChallengesAsync(weekId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        var week = weekResult.Value;
        if (await memberships.GetActiveAsync(week.GroupId, userId, cancellationToken) is null)
        {
            return CommonErrors.NotGroupMember;
        }

        return IsVisibleTo(week, userId) ? week : WeekErrors.NotFound;
    }

    private async Task<Result<Week>> GetEditableWeekAsync(int userId, int weekId, CancellationToken cancellationToken)
    {
        var weekResult = await GetVisibleWeekAsync(userId, weekId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        var week = weekResult.Value;
        if (week.CreatedById != userId)
        {
            return WeekErrors.AuthorOnly;
        }

        return week.IsEditable ? week : WeekErrors.NotEditable;
    }

    /// <summary>A group has at most one scheduled week, and it must start after the active one ends.</summary>
    private async Task<Result> CheckCanScheduleAsync(Week week, CancellationToken cancellationToken)
    {
        var weeks = await repository.GetForGroupAsync(week.GroupId, cancellationToken);
        if (weeks.Any(w => w.Id != week.Id && w.Status == WeekStatus.Scheduled))
        {
            return WeekErrors.AlreadyScheduled;
        }

        if (weeks.Any(w => w.Status == WeekStatus.Active && week.StartsAt < w.EndsAt))
        {
            return WeekErrors.OverlapsActiveWeek;
        }

        return Result.Success();
    }

    private async Task<Dictionary<int, Submission>> GetSubmissionsByChallengeAsync(
        IEnumerable<Challenge> challenges, int userId, CancellationToken cancellationToken)
    {
        var submissions = await repository.GetSubmissionsAsync(challenges.Select(c => c.Id).ToList(), cancellationToken);
        return submissions.Where(s => s.UserId == userId).ToDictionary(s => s.ChallengeId);
    }

    private bool StartsInFuture(Week week) => week.StartsAt > UtcNow;

    private static bool IsVisibleTo(Week week, int userId) =>
        week.Status != WeekStatus.Draft || week.CreatedById == userId;

    private static IEnumerable<Challenge> BuildChallenges(SaveWeekRequest request) =>
        request.Days.Select(day =>
        {
            var exercise = ExerciseCatalog.Get(day.ExerciseType);
            return new Challenge
            {
                DayIndex = day.DayIndex,
                ExerciseType = day.ExerciseType,
                Title = string.IsNullOrWhiteSpace(day.Title) ? exercise.Name : day.Title.Trim(),
                Target = day.Target,
                Unit = day.ExerciseType == ExerciseType.Custom ? day.Unit ?? exercise.Unit : exercise.Unit
            };
        });

    private static WeekDetailsResponse ToDetails(Week week, IReadOnlyDictionary<int, Submission> mySubmissions) => new(
        week.Id,
        week.GroupId,
        week.StartsAt,
        week.EndsAt,
        week.Status,
        week.CreatedById,
        week.CreatedBy.Nickname,
        week.Challenges
            .OrderBy(c => c.DayIndex)
            .Select(c => ToChallenge(c, mySubmissions.GetValueOrDefault(c.Id)))
            .ToList());

    private static ChallengeResponse ToChallenge(Challenge challenge, Submission? mine) => new(
        challenge.Id,
        challenge.DayIndex,
        challenge.StartsAt,
        challenge.EndsAt,
        challenge.ExerciseType,
        challenge.Title,
        challenge.Target,
        challenge.Unit,
        mine is null ? null : new MySubmissionResponse(mine.Id, mine.Status, mine.AiResult, mine.AiVerdict, mine.FinalVerdict));
}
