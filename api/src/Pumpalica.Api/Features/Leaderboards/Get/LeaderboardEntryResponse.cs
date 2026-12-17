namespace Pumpalica.Api.Features.Leaderboards.Get;

public sealed record LeaderboardEntryResponse(int Rank, int UserId, string Username, int Points, int WeeksWon, int Streak);
