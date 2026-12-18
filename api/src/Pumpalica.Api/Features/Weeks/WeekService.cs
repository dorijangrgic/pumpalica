using Pumpalica.Api.Application.Identity;
using Pumpalica.Api.Application.Memberships;
using Pumpalica.Api.Application.Notifications;
using Pumpalica.Api.Application.Persistence;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Domain.Rules;
using Pumpalica.Api.Features.Weeks.GetForGroup;
using Pumpalica.Api.Features.Weeks.GetResults;
using Pumpalica.Api.Features.Weeks.GetToday;
using Pumpalica.Api.Features.Weeks.Save;
using Pumpalica.Api.Features.Weeks.Shared;

namespace Pumpalica.Api.Features.Weeks;

internal sealed class WeekService(
    IWeekRepository repository,
    IMembershipRepository memberships,
    IUnitOfWork unitOfWork,
    INotificationPublisher notifications,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IWeekService
{
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<Result<WeekDetailsResponse>> CreateAsync(int groupId, SaveWeekRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var group = await repository.GetGroupReadOnlyAsync(groupId, cancellationToken);
        if (group is null)
        {
            return MembershipErrors.GroupNotFound;
        }

        if (await memberships.GetActiveReadOnlyAsync(groupId, userId, cancellationToken) is null)
        {
            return MembershipErrors.NotGroupMember;
        }

        var week = Week.Create(groupId, userId, UtcNow);
        week.Schedule(request.StartDate, group.TimeZone, BuildChallenges(request));
        if (!StartsTodayOrLater(week, group.TimeZone))
        {
            return WeekErrors.StartMustBeInFuture;
        }

        repository.Add(week);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(week.Id, cancellationToken);
    }

    public async Task<Result<WeekDetailsResponse>> UpdateAsync(int weekId, SaveWeekRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var weekResult = await GetEditableWeekAsync(userId, weekId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        var week = weekResult.Value;
        repository.RemoveChallenges(week.Challenges);
        week.Schedule(request.StartDate, week.Group.TimeZone, BuildChallenges(request));
        if (!StartsTodayOrLater(week, week.Group.TimeZone))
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

        return await GetAsync(week.Id, cancellationToken);
    }

    public async Task<Result<WeekDetailsResponse>> PublishAsync(int weekId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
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

        if (!StartsTodayOrLater(week, week.Group.TimeZone))
        {
            return WeekErrors.StartMustBeInFuture;
        }

        var canSchedule = await CheckCanScheduleAsync(week, cancellationToken);
        if (canSchedule.IsFailure)
        {
            return canSchedule.Error;
        }

        // A week that starts today begins right away, so today's challenge can be done at once.
        var startsNow = week.StartsAt <= UtcNow;
        week.Status = startsNow ? WeekStatus.Active : WeekStatus.Scheduled;
        week.PublishedAt = UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (startsNow)
        {
            var today = week.ChallengeAt(UtcNow) ?? week.Challenges.MinBy(c => c.DayIndex)!;
            await notifications.PublishAsync(
                await memberships.GetActiveMemberIdsAsync(week.GroupId, cancellationToken),
                NotificationTexts.WeekStarted(week.GroupId, week.Id, today.Title, today.Target, NotificationTexts.UnitLabel(today.Unit)),
                cancellationToken);
        }
        else
        {
            var recipients = (await memberships.GetActiveMemberIdsAsync(week.GroupId, cancellationToken)).Where(id => id != userId).ToList();
            await notifications.PublishAsync(
                recipients,
                NotificationTexts.WeekScheduled(week.GroupId, week.Id, week.CreatedBy.Username, TimeZones.LocalDate(week.StartsAt, week.Group.TimeZone)),
                cancellationToken);
        }

        return await GetAsync(week.Id, cancellationToken);
    }

    public async Task<Result> DeleteAsync(int weekId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var weekResult = await GetEditableWeekAsync(userId, weekId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        repository.Remove(weekResult.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<WeekSummaryResponse>>> GetForGroupAsync(int groupId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        if (await memberships.GetActiveReadOnlyAsync(groupId, userId, cancellationToken) is null)
        {
            return MembershipErrors.NotGroupMember;
        }

        var weeks = await repository.GetForGroupReadOnlyAsync(groupId, cancellationToken);
        IReadOnlyList<WeekSummaryResponse> response = weeks
            .Where(w => IsVisibleTo(w, userId))
            .OrderByDescending(w => w.StartsAt)
            .Select(WeekSummaryResponse.From)
            .ToList();
        return Result.Success(response);
    }

    public async Task<Result<WeekDetailsResponse>> GetAsync(int weekId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var weekResult = EnsureVisible(await repository.GetWithChallengesReadOnlyAsync(weekId, cancellationToken), userId);
        weekResult = await EnsureMemberAsync(weekResult, userId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        var week = weekResult.Value;
        var mySubmissions = await GetSubmissionsByChallengeAsync(week.Challenges, userId, cancellationToken);
        return WeekDetailsResponse.From(week, mySubmissions);
    }

    public async Task<Result<TodayResponse>> GetTodayAsync(int groupId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        if (await repository.GetGroupReadOnlyAsync(groupId, cancellationToken) is null)
        {
            return MembershipErrors.GroupNotFound;
        }

        if (await memberships.GetActiveReadOnlyAsync(groupId, userId, cancellationToken) is null)
        {
            return MembershipErrors.NotGroupMember;
        }

        var members = await repository.GetActiveMembersReadOnlyAsync(groupId, cancellationToken);
        var week = await repository.GetCurrentReadOnlyAsync(groupId, UtcNow, cancellationToken);
        var challenge = week?.ChallengeAt(UtcNow);
        if (week is null || challenge is null)
        {
            var idle = members.Select(m => new MemberTodayResponse(m.UserId, m.User.Username, false)).ToList();
            return TodayResponse.Idle(week?.Id, idle);
        }

        var submissions = await repository.GetSubmissionsReadOnlyAsync([challenge.Id], cancellationToken);
        var doneUserIds = submissions.Where(s => s.Status != SubmissionStatus.AwaitingUpload).Select(s => s.UserId).ToHashSet();
        var mine = submissions.SingleOrDefault(s => s.UserId == userId);

        var memberStatus = members
            .Select(m => new MemberTodayResponse(m.UserId, m.User.Username, doneUserIds.Contains(m.UserId)))
            .OrderByDescending(m => m.DoneToday)
            .ThenBy(m => m.Username)
            .ToList();

        return new TodayResponse(challenge.EndsAt, week.Id, challenge.DayIndex + 1, ChallengeResponse.From(challenge, mine), memberStatus);
    }

    public async Task<Result<WeekResultsResponse>> GetResultsAsync(int weekId, CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        var weekResult = EnsureVisible(await repository.GetWithChallengesReadOnlyAsync(weekId, cancellationToken), userId);
        weekResult = await EnsureMemberAsync(weekResult, userId, cancellationToken);
        if (weekResult.IsFailure)
        {
            return weekResult.Error;
        }

        var week = weekResult.Value;
        var points = await repository.SumPointsByUserAsync(week.Id, cancellationToken);
        var submissions = await repository.GetSubmissionsReadOnlyAsync(week.Challenges.Select(c => c.Id).ToList(), cancellationToken);
        var passedDays = submissions
            .Where(s => s.FinalVerdict == Verdict.Pass)
            .GroupBy(s => s.UserId)
            .ToDictionary(g => g.Key, g => g.Count());
        var members = await repository.GetActiveMembersReadOnlyAsync(week.GroupId, cancellationToken);
        var usernames = members.ToDictionary(m => m.UserId, m => m.User.Username);

        // Members who left still appear if they scored points this week.
        foreach (var userWithPoints in points.Keys.Where(id => !usernames.ContainsKey(id)))
        {
            usernames[userWithPoints] = await repository.GetUsernameAsync(userWithPoints, cancellationToken) ?? "?";
        }

        var ranked = WeekStandings.Rank(usernames.Keys.Select(id =>
            new Standing(id, points.GetValueOrDefault(id), passedDays.GetValueOrDefault(id))));
        var isFinished = week.Status == WeekStatus.Finished;

        var standings = ranked
            .Select(r => new WeekStandingResponse(r.UserId, usernames[r.UserId], r.Points, r.PassedDays, r.Rank, isFinished && r.IsWinner))
            .ToList();
        return new WeekResultsResponse(week.Id, week.Status, standings);
    }

    /// <summary>The week, if it exists and the user may see it (drafts only by their author).</summary>
    private static Result<Week> EnsureVisible(Week? week, int userId) =>
        week is not null && IsVisibleTo(week, userId) ? week : WeekErrors.NotFound;

    /// <summary>The week, if the user is an active member of its group.</summary>
    private async Task<Result<Week>> EnsureMemberAsync(Result<Week> weekResult, int userId, CancellationToken cancellationToken)
    {
        if (weekResult.IsFailure)
        {
            return weekResult;
        }

        return await memberships.GetActiveReadOnlyAsync(weekResult.Value.GroupId, userId, cancellationToken) is null
            ? MembershipErrors.NotGroupMember
            : weekResult;
    }

    /// <summary>A tracked week that the user wrote and that has not started yet.</summary>
    private async Task<Result<Week>> GetEditableWeekAsync(int userId, int weekId, CancellationToken cancellationToken)
    {
        var weekResult = EnsureVisible(await repository.GetWithChallengesAsync(weekId, cancellationToken), userId);
        weekResult = await EnsureMemberAsync(weekResult, userId, cancellationToken);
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
        var weeks = await repository.GetForGroupReadOnlyAsync(week.GroupId, cancellationToken);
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
        var submissions = await repository.GetSubmissionsReadOnlyAsync(challenges.Select(c => c.Id).ToList(), cancellationToken);
        return submissions.Where(s => s.UserId == userId).ToDictionary(s => s.ChallengeId);
    }

    /// <summary>A week may start today (it then begins on publish) or on any later day of the group's calendar.</summary>
    private bool StartsTodayOrLater(Week week, string groupTimeZone) =>
        week.StartsAt >= TimeZones.StartOfDayUtc(TimeZones.LocalDate(UtcNow, groupTimeZone), groupTimeZone);

    private static bool IsVisibleTo(Week week, int userId) =>
        week.Status != WeekStatus.Draft || week.CreatedById == userId;

    private static IEnumerable<Challenge> BuildChallenges(SaveWeekRequest request) =>
        request.Days.Select(day =>
        {
            var exercise = ExerciseCatalog.Get(day.ExerciseType);
            return Challenge.Create(
                day.DayIndex,
                day.ExerciseType,
                string.IsNullOrWhiteSpace(day.Title) ? exercise.Name : day.Title.Trim(),
                day.Target,
                day.ExerciseType == ExerciseType.Custom ? day.Unit ?? exercise.Unit : exercise.Unit);
        });
}
