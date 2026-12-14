using keymaster.Infrastructure.Workers;
using keymaster.Managers.Mail.Dtos;
using keymaster.Managers.Mail.Interfaces;

namespace keymaster.BgWorkers;

/// <summary>
/// Mailkøen: sender forfaldne mails hvert 10. sekund (højst Mail:BatchSize pr. tik). Hver mail claimes atomisk med en lease
/// for instansen (Owner), så to instanser aldrig sender den samme. Står stille, når SMTP ikke er sat op.
/// Registreres kun, når Workers:Enabled er true.
/// </summary>
public class MailQueueWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<MailQueueWorker> logger) : BackgroundService
{
    /// <summary>Instansens navn i leasen: maskinen og et id, der er nyt ved hver start.</summary>
    public string Owner { get; } = $"{Environment.MachineName}:{Guid.NewGuid():N}";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(MailSettings.Tick, timeProvider);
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
                    logger.LogError(ex, "{Worker} failed", nameof(MailQueueWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    public async Task<MailProcessResultDto> RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IMailManager>().ProcessDueAsync(Owner, cancellationToken);
        if (result.Claimed > 0)
        {
            logger.LogInformation("Mail queue: {Sent} sent, {Retrying} retrying, {DeadLetter} gave up, {Skipped} skipped",
                result.Sent, result.Retrying, result.DeadLetter, result.Skipped);
        }

        return result;
    }
}
