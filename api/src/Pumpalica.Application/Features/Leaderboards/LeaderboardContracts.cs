using Pumpalica.Domain.Enums;

namespace Pumpalica.Application.Features.Leaderboards;

public sealed record LeaderboardEntryResponse(int Rank, int UserId, string Nickname, int Points, int WeeksWon, int Streak);

/// <param name="From">Start of the period (UTC, inclusive); null for all time.</param>
/// <param name="To">End of the period (UTC, exclusive); null for all time.</param>
public sealed record LeaderboardResponse(LeaderboardPeriod Period, DateTime? From, DateTime? To, IReadOnlyList<LeaderboardEntryResponse> Entries);
