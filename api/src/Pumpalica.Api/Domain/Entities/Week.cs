using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Entities;

public class Week
{
    private Week()
    {
    }

    /// <summary>A new draft; <see cref="Schedule"/> sets its days.</summary>
    public static Week Create(int groupId, int createdById, DateTime createdAt) => new()
    {
        GroupId = groupId,
        CreatedById = createdById,
        Status = WeekStatus.Draft,
        CreatedAt = createdAt
    };

    public const int Days = 7;

    public int Id { get; set; }
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;
    public int CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;

    /// <summary>UTC instant of local midnight on the first day, in the group's time zone.</summary>
    public DateTime StartsAt { get; set; }

    /// <summary>UTC instant of local midnight after the last day (exclusive).</summary>
    public DateTime EndsAt { get; set; }

    public WeekStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? FinalizedAt { get; set; }
    public List<Challenge> Challenges { get; set; } = [];

    public bool IsEditable => Status is WeekStatus.Draft or WeekStatus.Scheduled;

    public Challenge? ChallengeAt(DateTime utc) => Challenges.SingleOrDefault(c => c.Contains(utc));

    /// <summary>
    /// Plans the week from a calendar day of the group: every day runs from local midnight to local midnight,
    /// stored as UTC (so a day can be 23 or 25 hours around daylight saving changes).
    /// </summary>
    public void Schedule(DateOnly firstDay, string groupTimeZone, IEnumerable<Challenge> challenges)
    {
        StartsAt = TimeZones.StartOfDayUtc(firstDay, groupTimeZone);
        EndsAt = TimeZones.StartOfDayUtc(firstDay.AddDays(Days), groupTimeZone);
        Challenges = challenges.OrderBy(c => c.DayIndex).ToList();

        foreach (var challenge in Challenges)
        {
            challenge.StartsAt = TimeZones.StartOfDayUtc(firstDay.AddDays(challenge.DayIndex), groupTimeZone);
            challenge.EndsAt = TimeZones.StartOfDayUtc(firstDay.AddDays(challenge.DayIndex + 1), groupTimeZone);
        }
    }
}
