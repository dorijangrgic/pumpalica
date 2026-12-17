using Pumpalica.Api.Domain.Common;
using Pumpalica.Api.Features.Weeks.GetForGroup;
using Pumpalica.Api.Features.Weeks.GetResults;
using Pumpalica.Api.Features.Weeks.Save;
using Pumpalica.Api.Features.Weeks.Shared;
using Pumpalica.Api.Features.Weeks.GetToday;

namespace Pumpalica.Api.Features.Weeks;

public interface IWeekService
{
    Task<Result<WeekDetailsResponse>> CreateAsync(int groupId, SaveWeekRequest request, CancellationToken cancellationToken);
    Task<Result<WeekDetailsResponse>> UpdateAsync(int weekId, SaveWeekRequest request, CancellationToken cancellationToken);
    Task<Result<WeekDetailsResponse>> PublishAsync(int weekId, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(int weekId, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<WeekSummaryResponse>>> GetForGroupAsync(int groupId, CancellationToken cancellationToken);
    Task<Result<WeekDetailsResponse>> GetAsync(int weekId, CancellationToken cancellationToken);
    Task<Result<TodayResponse>> GetTodayAsync(int groupId, CancellationToken cancellationToken);
    Task<Result<WeekResultsResponse>> GetResultsAsync(int weekId, CancellationToken cancellationToken);
}
