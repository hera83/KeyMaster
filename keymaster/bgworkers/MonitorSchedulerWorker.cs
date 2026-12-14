using keymaster.Infrastructure.Workers;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Managers.Monitoring.Interfaces;

namespace keymaster.BgWorkers;

/// <summary>
/// Kører overvågningens kontroller. Hvert 5. sekund oprettes manglende kontroller, og de forfaldne (højst Monitoring:BatchSize)
/// køres med højst Monitoring:MaxParallel services ad gangen. En services kontroller køres efter hinanden, så en service
/// aldrig får flere kald fra overvågningen samtidig. Hver kontrol har en lease (MonitorChecks.LeaseOwner), så to instanser
/// aldrig kører den samme, og en lease fra en instans, der gik ned, udløber efter timeout + 60 sekunder.
/// Giver hjerteslag hvert 30. sekund i en løkke for sig, så en lang kørsel ikke får overvågningen til at se død ud.
/// Registreres kun, når Workers:Enabled er true.
/// </summary>
public class MonitorSchedulerWorker(
    IServiceScopeFactory scopeFactory,
    MonitoringSettings settings,
    TimeProvider timeProvider,
    ILogger<MonitorSchedulerWorker> logger) : BackgroundService
{
    /// <summary>Lease-ejeren: maskine, proces og et tilfældigt id, så to instanser på samme maskine også er forskellige.</summary>
    public string Owner { get; } = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";

    private readonly DateTime startedAt = timeProvider.GetUtcNow().UtcDateTime;

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(LoopAsync(MonitoringSettings.HeartbeatInterval, BeatOnceAsync, stoppingToken),
            LoopAsync(MonitoringSettings.TickInterval, RunOnceAsync, stoppingToken));

    /// <summary>Gemmer et hjerteslag.</summary>
    public async Task BeatOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IMonitoringManager>().BeatAsync(Owner, startedAt, cancellationToken);
    }

    /// <summary>Ét tik: opretter manglende kontroller og kører de forfaldne. Antallet, der kørte.</summary>
    public async Task<int> RunOnceAsync(CancellationToken cancellationToken)
    {
        List<DueCheckDto> due;
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<IMonitoringManager>();
            await manager.EnsureChecksAsync(settings.BatchSize, cancellationToken);
            due = await manager.GetDueAsync(settings.BatchSize, cancellationToken);
        }

        if (due.Count == 0)
        {
            return 0;
        }

        var ran = 0;
        var options = new ParallelOptions { MaxDegreeOfParallelism = settings.MaxParallel, CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(due.GroupBy(x => x.ServiceId), options, async (group, token) =>
        {
            foreach (var check in group)
            {
                try
                {
                    // Et scope pr. kontrol: DbContext deles aldrig mellem parallelle kørsler.
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var result = await scope.ServiceProvider.GetRequiredService<IMonitoringManager>()
                        .RunAsync(check.CheckId, Owner, manual: false, token);
                    if (result.Outcome == MonitorRunOutcome.Ran)
                    {
                        Interlocked.Increment(ref ran);
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Monitor check {CheckId} failed", check.CheckId);
                }
            }
        });

        return ran;
    }

    private async Task LoopAsync(TimeSpan interval, Func<CancellationToken, Task> work, CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(interval, timeProvider);
        try
        {
            do
            {
                try
                {
                    await work(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(MonitorSchedulerWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }
}
