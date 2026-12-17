namespace Pumpalica.Api.Features.Weeks.Save;

/// <summary>Creates a draft week or replaces the days of an editable one.</summary>
/// <param name="StartDate">First day of the week in the group's calendar, picked from a list in the app; stored as UTC.</param>
public sealed record SaveWeekRequest(DateOnly StartDate, IReadOnlyList<ChallengeInput> Days);
