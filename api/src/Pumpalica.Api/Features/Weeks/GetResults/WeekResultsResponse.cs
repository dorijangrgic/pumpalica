using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Features.Weeks.GetResults;

public sealed record WeekResultsResponse(int WeekId, WeekStatus Status, IReadOnlyList<WeekStandingResponse> Standings);
