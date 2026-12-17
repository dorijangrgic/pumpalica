using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Entities;

/// <summary>One day of a week: a single exercise with a target, open from StartsAt to EndsAt (UTC).</summary>
public class Challenge
{
    private Challenge()
    {
    }

    /// <summary>A day of a week; its start and end are set when the week is scheduled.</summary>
    public static Challenge Create(int dayIndex, ExerciseType exerciseType, string title, int target, ExerciseUnit unit) => new()
    {
        DayIndex = dayIndex,
        ExerciseType = exerciseType,
        Title = title,
        Target = target,
        Unit = unit
    };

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
