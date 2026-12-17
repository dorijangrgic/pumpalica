using Pumpalica.Api.Features.Weeks.Shared;

namespace Pumpalica.Api.Features.Weeks.GetToday;

/// <param name="DeadlineAt">When today's challenge closes (UTC); null when there is no challenge today.</param>
public sealed record TodayResponse(
    DateTime? DeadlineAt,
    int? WeekId,
    int? DayNumber,
    ChallengeResponse? Challenge,
    IReadOnlyList<MemberTodayResponse> Members)
{
    /// <summary>No challenge today (no active week, or between its days).</summary>
    public static TodayResponse Idle(int? weekId, IReadOnlyList<MemberTodayResponse> members) =>
        new(null, weekId, null, null, members);
}
