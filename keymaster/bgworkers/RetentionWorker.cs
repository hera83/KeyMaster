using keymaster.Managers.Retention.Dtos;
using keymaster.Managers.Retention.Interfaces;

namespace keymaster.BgWorkers;

/// <summary>
/// Sletter revisionslog, mailhistorik og driftshistorik efter opbevaringstiderne under Administration → Generelt
/// (<see cref="IRetentionManager.RunAsync"/>). Kører hver time, første gang 2 minutter efter start. Overvågningens målinger
/// ryddes af MonitorRetentionWorker. Registreres kun, når Workers:Enabled er true.
/// </summary>
public class RetentionWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<RetentionWorker> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    public static readonly TimeSpan FirstDelay = TimeSpan.FromMinutes(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(FirstDelay, timeProvider, stoppingToken);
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
                    logger.LogError(ex, "{Worker} failed", nameof(RetentionWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Task.Delay og WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    public async Task<DataRetentionResultDto> RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IRetentionManager>().RunAsync(cancellationToken);
        if (result.Total > 0)
        {
            logger.LogInformation(
                "Retention deleted {AuditEntries} audit entries, {Mails} mails, {SyncRuns} sync runs, {Incidents} incidents, {OutboxEvents} outbox events and {McpCatalogChanges} MCP catalog changes",
                result.AuditEntries, result.Mails, result.SyncRuns, result.Incidents, result.OutboxEvents, result.McpCatalogChanges);
        }

        return result;
    }
}
