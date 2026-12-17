using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Entities;

/// <summary>One day of a week: a single exercise with a target, open from StartsAt to EndsAt (UTC).</summary>
public class Challenge
{
    public int Id { get; set; }
    public int WeekId { get; set; }
    public Week Week { get; set; } = null!;
    public int DayIndex { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public ExerciseType ExerciseType { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Target { get; set; }
    public ExerciseUnit Unit { get; set; }

    public bool Contains(DateTime utc) => utc >= StartsAt && utc < EndsAt;
}
