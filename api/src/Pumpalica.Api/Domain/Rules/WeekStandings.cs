namespace Pumpalica.Api.Domain.Rules;

public sealed record Standing(int UserId, int Points, int PassedDays);

public sealed record RankedStanding(int UserId, int Points, int PassedDays, int Rank, bool IsWinner);

public static class WeekStandings
{
    /// <summary>
    /// Most points wins; on a tie more passed days wins; if that is equal too, the winners share the week.
    /// Nobody wins a week without points.
    /// </summary>
    public static IReadOnlyList<RankedStanding> Rank(IEnumerable<Standing> standings)
    {
        var ordered = standings
            .OrderByDescending(s => s.Points)
            .ThenByDescending(s => s.PassedDays)
            .ToList();

        var best = ordered.FirstOrDefault();
        var ranked = new List<RankedStanding>(ordered.Count);
        for (var i = 0; i < ordered.Count; i++)
        {
            var current = ordered[i];
            var sharesPreviousRank = i > 0
                && current.Points == ordered[i - 1].Points
                && current.PassedDays == ordered[i - 1].PassedDays;
            var rank = sharesPreviousRank ? ranked[i - 1].Rank : i + 1;
            var isWinner = best is { Points: > 0 }
                && current.Points == best.Points
                && current.PassedDays == best.PassedDays;

            ranked.Add(new RankedStanding(current.UserId, current.Points, current.PassedDays, rank, isWinner));
        }

        return ranked;
    }
}
