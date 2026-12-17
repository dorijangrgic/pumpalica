namespace Pumpalica.Api.Features.Weeks.GetToday;

public sealed record MemberTodayResponse(int UserId, string Username, bool DoneToday);
