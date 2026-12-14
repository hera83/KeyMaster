using keymaster.Infrastructure.Workers;
using keymaster.Managers.KeySync.Interfaces;

namespace keymaster.BgWorkers;

/// <summary>
/// Synkroniserer aktive services' nøgler fra KeyController hvert Sync:IntervalSeconds (standard 3600).
/// Tjekker hvert minut (eller oftere ved et kortere interval), hvilke services der er forfaldne, og tager højst
/// <see cref="BatchSize"/> ad gangen. Leasen pr. service sikrer, at to instanser aldrig synkroniserer samme service samtidig.
/// Registreres kun, når Workers:Enabled er true.
/// </summary>
public class KeySyncWorker(
    IServiceScopeFactory scopeFactory,
    WorkerSettings settings,
    TimeProvider timeProvider,
    ILogger<KeySyncWorker> logger) : BackgroundService
{
    public const int BatchSize = 20;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = settings.SyncInterval;
        var tick = interval < TimeSpan.FromMinutes(1) ? interval : TimeSpan.FromMinutes(1);
        using var timer = new PeriodicTimer(tick, timeProvider);
        try
        {
            do
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var manager = scope.ServiceProvider.GetRequiredService<IKeySyncManager>();
                    await manager.SyncDueAsync(interval, BatchSize, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(KeySyncWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }
}
