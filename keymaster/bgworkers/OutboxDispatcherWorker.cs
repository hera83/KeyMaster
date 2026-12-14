using keymaster.Infrastructure.Workers;
using keymaster.Managers.Notifications.Dtos;
using keymaster.Managers.Notifications.Interfaces;

namespace keymaster.BgWorkers;

/// <summary>
/// Outboxen: gør hændelser (åbnet, eskaleret og løst) og nøglehændelser (fornyet og tilbagekaldt) til mails hvert 10. sekund.
/// Hver hændelse markeres som behandlet med en note. Dedup i mailkøen gør det sikkert at køre på flere instanser.
/// Registreres kun, når Workers:Enabled er true.
/// </summary>
public class OutboxDispatcherWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<OutboxDispatcherWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(MailSettings.OutboxTick, timeProvider);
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
                    logger.LogError(ex, "{Worker} failed", nameof(OutboxDispatcherWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    public async Task<OutboxDispatchResultDto> RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<INotificationManager>().DispatchOutboxAsync(cancellationToken);
        if (result.Processed > 0 || result.Failed > 0)
        {
            logger.LogInformation("Outbox: {Processed} processed, {Enqueued} mails enqueued, {Failed} failed",
                result.Processed, result.Enqueued, result.Failed);
        }

        return result;
    }
}
