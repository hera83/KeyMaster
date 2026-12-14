using keymaster.Infrastructure.Workers;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Managers.Monitoring.Interfaces;

namespace keymaster.BgWorkers;

/// <summary>
/// Tæller overvågningens målinger sammen pr. time og døgn og sletter rå målinger og timeaggregater efter
/// Monitoring:RawRetentionDays (90) og døgnaggregater efter Monitoring:AggregateRetentionDays (365). Kører hvert 5. minut.
/// Registreres kun, når Workers:Enabled er true.
/// </summary>
public class MonitorRetentionWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<MonitorRetentionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(MonitoringSettings.RetentionInterval, timeProvider);
        try
        {
            do
            {
                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(MonitorRetentionWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    public async Task<RetentionResultDto> RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IMonitoringManager>().AggregateAndCleanAsync(cancellationToken);
        if (result.ResultsDeleted > 0 || result.AggregatesDeleted > 0)
        {
            logger.LogInformation("Monitoring retention deleted {Results} results and {Aggregates} aggregates",
                result.ResultsDeleted, result.AggregatesDeleted);
        }

        return result;
    }
}
