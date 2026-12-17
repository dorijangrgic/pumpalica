using Pumpalica.Api.Domain.Entities;
using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Weeks.Shared;

public sealed record WeekDetailsResponse(
    int Id,
    int GroupId,
    DateTime StartsAt,
    DateTime EndsAt,
    WeekStatus Status,
    int CreatedById,
    string CreatedBy,
    IReadOnlyList<ChallengeResponse> Days)
{
    /// <summary>Needs the week's author and challenges loaded.</summary>
    /// <param name="mySubmissions">The caller's submissions by challenge id.</param>
    public static WeekDetailsResponse From(Week week, IReadOnlyDictionary<int, Submission> mySubmissions) => new(
        week.Id,
        week.GroupId,
        week.StartsAt,
        week.EndsAt,
        week.Status,
        week.CreatedById,
        week.CreatedBy.Username,
        week.Challenges
            .OrderBy(c => c.DayIndex)
            .Select(c => ChallengeResponse.From(c, mySubmissions.GetValueOrDefault(c.Id)))
            .ToList());
}
