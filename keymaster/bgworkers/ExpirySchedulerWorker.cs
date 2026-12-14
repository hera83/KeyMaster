using keymaster.Infrastructure.Workers;
using keymaster.Managers.Notifications.Dtos;
using keymaster.Managers.Notifications.Interfaces;

namespace keymaster.BgWorkers;

/// <summary>
/// Påmindelser om udløb: annullerer forældede påmindelser og lægger det aktuelle trin i kø for hver nøgle efter
/// Notifications:ExpiryIntervalSeconds (standard 10 minutter), første gang 30 sekunder efter start. Idempotent, så flere
/// instanser kan køre samtidig: dedup i mailkøen forhindrer dubletter. Registreres kun, når Workers:Enabled er true.
/// </summary>
public class ExpirySchedulerWorker(
    IServiceScopeFactory scopeFactory,
    MailSettings mailSettings,
    TimeProvider timeProvider,
    ILogger<ExpirySchedulerWorker> logger) : BackgroundService
{
    public static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(StartDelay, timeProvider, stoppingToken);
            using var timer = new PeriodicTimer(mailSettings.ExpiryInterval, timeProvider);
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
                    logger.LogError(ex, "{Worker} failed", nameof(ExpirySchedulerWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Task.Delay og WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    public async Task<ExpiryScheduleResultDto> RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<INotificationManager>().ScheduleExpiryAsync(null, cancellationToken);
        if (result.Enqueued > 0 || result.Superseded > 0)
        {
            logger.LogInformation("Expiry reminders: {Enqueued} enqueued, {Superseded} superseded, {Keys} keys checked",
                result.Enqueued, result.Superseded, result.Keys);
        }

        return result;
    }
}
