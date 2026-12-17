namespace Pumpalica.Api.Features.Weeks.GetResults;

public sealed record WeekStandingResponse(int UserId, string Username, int Points, int PassedDays, int Rank, bool IsWinner);
