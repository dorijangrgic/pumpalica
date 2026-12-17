namespace Pumpalica.Api.Features.Lifecycle;

/// <summary>
/// Runs the week lifecycle and the daily reminders on a timer inside the API. Can later move to an Azure Function (Timer trigger)
/// that calls the same <see cref="IWeekLifecycleService"/>.
/// </summary>
public sealed class WeekLifecycleWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<WeekLifecycleWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(configuration.GetValue("BackgroundJobs:LifecycleIntervalMinutes", 5));
        using var timer = new PeriodicTimer(interval);

        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IWeekLifecycleService>().RunAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Week lifecycle run failed");
            }

            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IDailyReminderService>().RunAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Daily reminders run failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
