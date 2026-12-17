using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Weeks.GetForGroup;

public sealed record WeekSummaryResponse(int Id, DateTime StartsAt, DateTime EndsAt, WeekStatus Status, int CreatedById, string CreatedBy)
{
    /// <summary>Needs the week's author loaded.</summary>
    public static WeekSummaryResponse From(Week week) =>
        new(week.Id, week.StartsAt, week.EndsAt, week.Status, week.CreatedById, week.CreatedBy.Username);
}
