using keymaster.Managers.Incidents.Dtos;
using keymaster.Managers.Incidents.Interfaces;

namespace keymaster.BgWorkers;

/// <summary>
/// Alarmcentralen: vurderer hændelserne ud fra overvågningens tilstand hvert 10. sekund (første gang efter 30 sekunder,
/// så overvågningen har givet hjerteslag efter en genstart). Kun én instans vurderer ad gangen (leasen alarms:evaluate).
/// Registreres kun, når Workers:Enabled er true.
/// </summary>
public class AlarmWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<AlarmWorker> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    public static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(StartDelay, timeProvider, stoppingToken);
            using var timer = new PeriodicTimer(Interval, timeProvider);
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
                    logger.LogError(ex, "{Worker} failed", nameof(AlarmWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Task.Delay og WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    public async Task<IncidentEvaluationResultDto> RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IIncidentManager>().EvaluateAsync(cancellationToken);
        if (result.Opened > 0 || result.Resolved > 0)
        {
            logger.LogInformation("Alarms evaluated: {Opened} opened, {Updated} updated, {Resolved} resolved",
                result.Opened, result.Updated, result.Resolved);
        }

        return result;
    }
}
