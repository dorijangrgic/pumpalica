namespace Pumpalica.Api.Features.Lifecycle;

/// <summary>
/// Moves weeks and submissions forward in time: starts scheduled weeks, closes voting,
/// awards points and finishes weeks. Safe to run repeatedly.
/// </summary>
public interface IWeekLifecycleService
{
    Task RunAsync(CancellationToken cancellationToken);
}
