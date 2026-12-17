using Microsoft.Extensions.Options;
using Pumpalica.Api.Common;
using Pumpalica.Api.Common.Abstractions;
using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;
using Pumpalica.Api.Domain.Rules;

namespace Pumpalica.Api.Features.Lifecycle;

/// <summary>
/// Daily pushes for active weeks: a morning reminder at each member's own reminder time
/// (on the first day it announces the week) and an evening nudge to members who have not sent a video yet.
/// Each member gets each push at most once per challenge day. Safe to run repeatedly.
/// </summary>
public interface IDailyReminderService
{
    Task RunAsync(CancellationToken cancellationToken);
}

internal sealed class DailyReminderService(
    ILifecycleRepository repository,
    IUnitOfWork unitOfWork,
    INotificationPublisher notifications,
    IOptions<GameRules> gameRules,
    TimeProvider timeProvider) : IDailyReminderService
{
    private readonly GameRules _rules = gameRules.Value;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var weeks = await repository.GetWeeksAsync([WeekStatus.Active], cancellationToken);
        foreach (var week in weeks)
        {
            var challenge = week.ChallengeAt(now);
            if (challenge is not null)
            {
                await RemindAsync(week, challenge, now, cancellationToken);
            }
        }
    }

    private async Task RemindAsync(Week week, Challenge challenge, DateTime now, CancellationToken cancellationToken)
    {
        var day = TimeZones.LocalDate(challenge.StartsAt, week.Group.TimeZone);
        var members = await repository.GetMembersForRemindersAsync(week.GroupId, cancellationToken);
        var pending = members
            .Where(m => m.LastReminderOn != day || m.LastEveningReminderOn != day)
            .ToList();
        if (pending.Count == 0)
        {
            return;
        }

        var done = await repository.GetSubmittedUserIdsAsync(challenge.Id, cancellationToken);
        var morning = new List<int>();
        var evening = new List<int>();

        foreach (var member in pending)
        {
            var morningAt = Max(challenge.StartsAt, TimeZones.AtLocalTimeUtc(day, member.User.ReminderTime, member.User.TimeZone));
            var eveningAt = Max(challenge.StartsAt, TimeZones.AtLocalTimeUtc(day, _rules.EveningReminderTime, member.User.TimeZone));
            var hasVideo = done.Contains(member.UserId);

            if (member.LastReminderOn != day && now >= morningAt)
            {
                member.LastReminderOn = day;
                // A week published after the reminder time already announced itself with a push.
                if (!hasVideo && (week.PublishedAt is null || week.PublishedAt < morningAt))
                {
                    morning.Add(member.UserId);
                }

                // A late reminder time (after the evening one) replaces the evening push.
                if (now >= eveningAt)
                {
                    member.LastEveningReminderOn = day;
                }

                continue;
            }

            if (member.LastReminderOn == day && member.LastEveningReminderOn != day && now >= eveningAt)
            {
                member.LastEveningReminderOn = day;
                if (!hasVideo)
                {
                    evening.Add(member.UserId);
                }
            }
        }

        // Marks are saved first, so a failed delivery never turns into a repeated push.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var unit = Notifications.UnitLabel(challenge.Unit);
        var morningMessage = challenge.DayIndex == 0
            ? Notifications.WeekStarted(week.GroupId, week.Id, challenge.Title, challenge.Target, unit)
            : Notifications.DailyReminder(week.GroupId, challenge.DayIndex + 1, challenge.Title, challenge.Target, unit);
        await notifications.PublishAsync(morning, morningMessage, cancellationToken);
        await notifications.PublishAsync(evening, Notifications.EveningReminder(week.GroupId, challenge.Title), cancellationToken);
    }

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
}
