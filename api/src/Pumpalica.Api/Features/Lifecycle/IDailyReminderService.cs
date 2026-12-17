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
