using System.Globalization;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Settings;
using keymaster.Managers.Retention.Dtos;
using keymaster.Managers.Retention.Interfaces;
using keymaster.Repositories.AuditEntries.Interfaces;
using keymaster.Repositories.Incidents.Interfaces;
using keymaster.Repositories.McpCatalogSnapshots.Interfaces;
using keymaster.Repositories.NotificationJobs.Interfaces;
using keymaster.Repositories.OutboxEvents.Interfaces;
using keymaster.Repositories.SyncRuns.Interfaces;

namespace keymaster.Managers.Retention;

public class RetentionManager(
    IAuditEntryRepository auditEntryRepository,
    INotificationJobRepository notificationJobRepository,
    ISyncRunRepository syncRunRepository,
    IIncidentRepository incidentRepository,
    IOutboxEventRepository outboxEventRepository,
    IMcpCatalogSnapshotRepository catalogRepository,
    SystemSettingsProvider settings,
    IAuditTrail auditTrail,
    TimeProvider timeProvider) : IRetentionManager
{
    public async Task<DataRetentionResultDto> RunAsync(CancellationToken cancellationToken = default)
    {
        var current = settings.Current;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var auditCutoff = now.AddDays(-current.AuditRetentionDays);
        var mailCutoff = now.AddDays(-current.MailRetentionDays);
        var historyCutoff = now.AddDays(-current.HistoryRetentionDays);

        var result = new DataRetentionResultDto
        {
            AuditEntries = await auditEntryRepository.DeleteOlderThanAsync(auditCutoff, cancellationToken),
            Mails = await notificationJobRepository.DeleteFinishedBeforeAsync(mailCutoff, cancellationToken),
            SyncRuns = await syncRunRepository.DeleteOlderThanAsync(historyCutoff, cancellationToken)
        };

        // Hændelser, der henviser til det seneste MCP-katalog, beholdes, så kataloget ikke giver en ny hændelse.
        var latestCatalogs = (await catalogRepository.GetLatestSnapshotIdsAsync(cancellationToken))
            .Select(x => x.ToString("N")).ToList();
        result.Incidents = await incidentRepository.DeleteResolvedBeforeAsync(historyCutoff, latestCatalogs, cancellationToken);
        result.OutboxEvents = await outboxEventRepository.DeleteProcessedBeforeAsync(historyCutoff, cancellationToken);
        result.McpCatalogChanges = await catalogRepository.DeleteChangesBeforeAsync(historyCutoff, cancellationToken);

        if (result.Total > 0)
        {
            await auditTrail.RecordAsync(new AuditRecord
            {
                Action = AuditActions.RetentionDeleted,
                TargetType = AuditTargets.Retention,
                TargetName = "Revisionslog, mailhistorik og driftshistorik",
                Reason = string.Create(CultureInfo.InvariantCulture,
                    $"Opbevaringstid: revisionslog {current.AuditRetentionDays} dage, mailhistorik {current.MailRetentionDays} dage, driftshistorik {current.HistoryRetentionDays} dage."),
                Changes = Describe(result)
            }, cancellationToken);
        }

        return result;
    }

    private static string Describe(DataRetentionResultDto result) => string.Join("; ", new (string Name, int Count)[]
        {
            ("Revisionslog", result.AuditEntries),
            ("Mails", result.Mails),
            ("Synkroniseringer", result.SyncRuns),
            ("Hændelser", result.Incidents),
            ("Outbox-hændelser", result.OutboxEvents),
            ("MCP-ændringer", result.McpCatalogChanges)
        }
        .Where(x => x.Count > 0)
        .Select(x => string.Create(CultureInfo.InvariantCulture, $"{x.Name}: {x.Count} slettet")));
}
