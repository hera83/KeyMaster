using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Incidents.Dtos;
using keymaster.Managers.Incidents.Interfaces;
using keymaster.Repositories.AlarmRules.Dtos;
using keymaster.Repositories.AlarmRules.Interfaces;
using keymaster.Repositories.AuditEntries.Dtos;
using keymaster.Repositories.AuditEntries.Interfaces;
using keymaster.Repositories.Incidents.Dtos;
using keymaster.Repositories.Incidents.Interfaces;
using keymaster.Repositories.Leases.Interfaces;
using keymaster.Repositories.MaintenanceWindows.Dtos;
using keymaster.Repositories.MaintenanceWindows.Interfaces;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;
using keymaster.Repositories.McpCatalogSnapshots.Interfaces;
using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Repositories.MonitorChecks.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Repositories.SyncRuns.Interfaces;
using keymaster.Repositories.WorkerHeartbeats.Interfaces;

namespace keymaster.Managers.Incidents;

/// <summary>
/// Alarmcentralen: vurderer overvågningens tilstand (MonitorChecks, synkroniseringen, MCP-kataloget og hjerteslaget) efter
/// alarmreglerne og gemmer hændelser med tidslinje og notifikationer i outboxen. Kvittering og kommentarer fra brugerne.
/// </summary>
public class IncidentManager(
    IIncidentRepository incidentRepository,
    IAlarmRuleRepository alarmRuleRepository,
    IMaintenanceWindowRepository maintenanceRepository,
    IServiceRepository serviceRepository,
    IMonitorCheckRepository checkRepository,
    IMcpCatalogSnapshotRepository catalogRepository,
    ISyncRunRepository syncRunRepository,
    IWorkerHeartbeatRepository heartbeatRepository,
    IAuditEntryRepository auditEntryRepository,
    ILeaseRepository leaseRepository,
    IAuditTrail auditTrail,
    TimeProvider timeProvider,
    ILogger<IncidentManager> logger) : IIncidentManager
{
    public const string LeaseName = "alarms:evaluate";

    public static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(2);

    /// <summary>Nøgletallet Løste tæller hændelser løst inden for så mange dage.</summary>
    public const int ResolvedDays = 7;

    public const int CommentMaxLength = 1000;

    public const int HistoryCount = 150;

    public async Task<IncidentEvaluationResultDto> EvaluateAsync(CancellationToken cancellationToken = default)
    {
        var owner = $"{System.Environment.MachineName}:{Guid.NewGuid():N}";
        if (!await leaseRepository.TryAcquireAsync(LeaseName, owner, LeaseDuration, cancellationToken))
        {
            return new IncidentEvaluationResultDto { Ran = false };
        }

        try
        {
            return await EvaluateUnderLeaseAsync(cancellationToken);
        }
        finally
        {
            await leaseRepository.ReleaseAsync(LeaseName, owner, CancellationToken.None);
        }
    }

    private async Task<IncidentEvaluationResultDto> EvaluateUnderLeaseAsync(CancellationToken cancellationToken)
    {
        var now = Now();
        var result = new IncidentEvaluationResultDto { Ran = true };
        var rules = await alarmRuleRepository.GetAllAsync(cancellationToken);
        var windows = await maintenanceRepository.GetActiveAsync(now, cancellationToken);
        var active = (await incidentRepository.GetActiveAsync(cancellationToken)).ToDictionary(x => x.DedupKey);

        // Alle services, der ikke er arkiveret, og arkiverede services med en aktiv hændelse (den lukkes).
        var ids = await serviceRepository.GetVisibleIdsAsync(new ServiceAccessDto { AllServices = true }, cancellationToken);
        ids.AddRange(active.Values.Where(x => x.ServiceId is not null).Select(x => x.ServiceId!.Value).Except(ids));
        var services = await serviceRepository.GetManyAsync(ids, cancellationToken);
        var activeServices = services.Where(x => x.Status == ServiceStatus.Active).ToList();
        var activeIds = activeServices.Select(x => x.Id).ToList();

        var checks = (await checkRepository.GetByServicesAsync(activeIds, cancellationToken))
            .GroupBy(x => x.ServiceId).ToDictionary(x => x.Key, x => x.ToList());
        var catalogs = (await catalogRepository.GetLatestStatesAsync(activeIds, cancellationToken)).ToDictionary(x => x.ServiceId);
        var usedSources = await incidentRepository.GetUsedSourceRefsAsync(AlarmEventType.McpCatalogChanged,
            catalogs.Values.Select(x => x.SnapshotId.ToString("N")).ToList(), cancellationToken);

        foreach (var service in activeServices)
        {
            var serviceChecks = checks.GetValueOrDefault(service.Id) ?? [];
            var inMaintenance = IncidentRules.InMaintenance(windows, service.Id, service.Environment);
            foreach (var eventType in IncidentRules.ServiceEventTypes)
            {
                var rule = IncidentRules.ResolveRule(rules, eventType, service.Id, service.Environment);
                var candidate = NewCandidate(eventType, service);
                var existing = active.GetValueOrDefault(candidate.DedupKey);
                switch (eventType)
                {
                    case AlarmEventType.EndpointDown:
                        candidate.Signals = IncidentRules.EndpointDownSignals(serviceChecks, rule);
                        break;
                    case AlarmEventType.MasterKeyRejected:
                        candidate.Signals = [IncidentRules.MasterKeySignal(serviceChecks.FirstOrDefault(x => x.Kind == MonitorCheckKind.KeyController), rule)];
                        break;
                    case AlarmEventType.CertificateExpiring:
                        candidate.Signals = [IncidentRules.CertificateSignal(serviceChecks.FirstOrDefault(x => x.Kind == MonitorCheckKind.Tls), rule, now)];
                        break;
                    case AlarmEventType.McpCatalogChanged:
                        var state = catalogs.GetValueOrDefault(service.Id);
                        var (signal, sourceRef) = IncidentRules.CatalogSignal(state, service.UrlFor(ServiceEndpointKind.Mcp) is not null,
                            existing, state is not null && usedSources.Contains(state.SnapshotId.ToString("N")), rule);
                        candidate.Signals = [signal];
                        candidate.SourceRef = sourceRef;
                        break;
                    case AlarmEventType.SyncFailing:
                        var lastError = service.KeysSyncFailures >= rule.FailureThreshold
                            ? (await syncRunRepository.GetRecentAsync(service.Id, 1, cancellationToken)).FirstOrDefault()?.ErrorMessage
                            : null;
                        candidate.Signals = [IncidentRules.SyncSignal(service, rule, lastError)];
                        break;
                }

                await SaveAsync(IncidentRules.Evaluate(existing, candidate, rule, inMaintenance, now), result, cancellationToken);
            }
        }

        // Arkiverede services overvåges ikke længere: deres aktive hændelser løses. Pausede og kladder røres ikke.
        foreach (var service in services.Where(x => x.Status == ServiceStatus.Archived))
        {
            foreach (var incident in active.Values.Where(x => x.ServiceId == service.Id))
            {
                var candidate = NewCandidate(incident.EventType, service);
                candidate.Signals = incident.Endpoints.Select(x => new EndpointSignal(x.Interface, SignalState.NotMonitored)).ToList();
                var rule = IncidentRules.ResolveRule(rules, incident.EventType, service.Id, service.Environment);
                await SaveAsync(IncidentRules.Evaluate(incident, candidate, rule, false, now), result, cancellationToken);
            }
        }

        // KeyMasters egen overvågning.
        var heartbeat = await heartbeatRepository.GetAsync(MonitoringSettings.HeartbeatName, cancellationToken);
        var workerCandidate = new IncidentCandidate
        {
            EventType = AlarmEventType.MonitoringNotRunning,
            DedupKey = IncidentRules.DedupKey(null, AlarmEventType.MonitoringNotRunning),
            Signals = [IncidentRules.WorkerSignal(heartbeat?.BeatAt, now)]
        };
        var workerRule = IncidentRules.ResolveRule(rules, AlarmEventType.MonitoringNotRunning, null, null);
        await SaveAsync(IncidentRules.Evaluate(active.GetValueOrDefault(workerCandidate.DedupKey), workerCandidate, workerRule,
            IncidentRules.InMaintenance(windows, null, null), now), result, cancellationToken);

        return result;
    }

    private static IncidentCandidate NewCandidate(AlarmEventType eventType, ServiceDto service) => new()
    {
        EventType = eventType,
        ServiceId = service.Id,
        ServiceName = service.Name,
        Environment = service.Environment,
        DedupKey = IncidentRules.DedupKey(service.Id, eventType)
    };

    private async Task SaveAsync(SaveIncidentDto? dto, IncidentEvaluationResultDto result, CancellationToken cancellationToken)
    {
        if (dto is null)
        {
            return;
        }

        var (saved, _) = await incidentRepository.SaveAsync(dto, cancellationToken);
        if (saved != SaveIncidentResult.Saved)
        {
            // En samtidig evaluering (fx fra en anden instans efter et lease-udløb) har gemt hændelsen først.
            logger.LogInformation("Incident {DedupKey} was not saved: {Result}", dto.DedupKey, saved);
            result.Skipped++;
            return;
        }

        if (dto.Id is null)
        {
            result.Opened++;
        }
        else if (dto.Status == IncidentStatus.Resolved)
        {
            result.Resolved++;
        }
        else
        {
            result.Updated++;
        }
    }

    public async Task<IncidentListDto> SearchAsync(ServiceAccessDto access, SearchIncidentsDto search, CancellationToken cancellationToken = default)
    {
        var visible = access.AllServices ? null : await serviceRepository.GetVisibleIdsAsync(access, cancellationToken);
        search.VisibleServiceIds = visible;
        search.IncludeGlobal = true;
        return new IncidentListDto
        {
            Result = await incidentRepository.SearchAsync(search, cancellationToken),
            Counts = await incidentRepository.CountAsync(visible, true, Now().AddDays(-ResolvedDays), cancellationToken)
        };
    }

    public Task<IncidentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        incidentRepository.GetByIdAsync(id, cancellationToken);

    public Task<IncidentDetailsDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        incidentRepository.GetDetailsAsync(id, cancellationToken);

    public async Task<IncidentActionResult> AcknowledgeAsync(Guid id, IncidentNoteDto note, CancellationToken cancellationToken = default)
    {
        var comment = note.Text?.Trim();
        if (comment?.Length > CommentMaxLength)
        {
            return IncidentActionResult.Invalid;
        }

        var incident = await incidentRepository.GetByIdAsync(id, cancellationToken);
        if (incident is null)
        {
            return IncidentActionResult.NotFound;
        }

        var text = string.IsNullOrEmpty(comment) ? "Hændelsen er kvitteret." : $"Hændelsen er kvitteret: {comment}";
        var acknowledged = await incidentRepository.AcknowledgeAsync(id, Event(IncidentEventKind.Acknowledged, text, note), cancellationToken);
        if (acknowledged != AcknowledgeIncidentResult.Success)
        {
            return acknowledged == AcknowledgeIncidentResult.NotFound ? IncidentActionResult.NotFound : IncidentActionResult.NotOpen;
        }

        await auditTrail.RecordAsync(Record(incident, AuditActions.IncidentAcknowledged, comment), cancellationToken);
        return IncidentActionResult.Success;
    }

    public async Task<IncidentActionResult> CommentAsync(Guid id, IncidentNoteDto note, CancellationToken cancellationToken = default)
    {
        var comment = note.Text?.Trim();
        if (string.IsNullOrEmpty(comment) || comment.Length > CommentMaxLength)
        {
            return IncidentActionResult.Invalid;
        }

        var incident = await incidentRepository.GetByIdAsync(id, cancellationToken);
        if (incident is null || !await incidentRepository.AddCommentAsync(id, Event(IncidentEventKind.Comment, comment, note), cancellationToken))
        {
            return IncidentActionResult.NotFound;
        }

        await auditTrail.RecordAsync(Record(incident, AuditActions.IncidentCommented, comment), cancellationToken);
        return IncidentActionResult.Success;
    }

    public async Task<List<ServiceHistoryEntryDto>> GetServiceHistoryAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        List<ServiceHistoryEntryDto> entries = [];

        var incidents = await incidentRepository.SearchAsync(
            new SearchIncidentsDto { ServiceId = serviceId, IncludeGlobal = false, PageSize = 50 }, cancellationToken);
        foreach (var incident in incidents.Items)
        {
            entries.Add(new ServiceHistoryEntryDto
            {
                At = incident.OpenedAt.AsUtc(),
                Kind = ServiceHistoryEntryKind.Incident,
                Title = $"Hændelse I-{incident.Number} åbnet: {incident.Title}",
                Detail = incident.Summary,
                Actor = "Overvågningen",
                Failed = incident.IsActive,
                IncidentId = incident.Id
            });
            if (incident.ResolvedAt is { } resolvedAt)
            {
                entries.Add(new ServiceHistoryEntryDto
                {
                    At = resolvedAt.AsUtc(),
                    Kind = ServiceHistoryEntryKind.Incident,
                    Title = $"Hændelse I-{incident.Number} løst: {incident.Title}",
                    Actor = "Overvågningen",
                    IncidentId = incident.Id
                });
            }
        }

        foreach (var run in await syncRunRepository.GetRecentAsync(serviceId, 50, cancellationToken))
        {
            entries.Add(new ServiceHistoryEntryDto
            {
                At = run.StartedAt.AsUtc(),
                Kind = ServiceHistoryEntryKind.Sync,
                Title = $"Synkronisering af nøgler: {run.Outcome.GetDisplayName().ToLowerInvariant()}",
                Detail = run.Outcome == SyncRunOutcome.Failed
                    ? run.ErrorMessage
                    : run.KeyCount is { } count ? $"{count} nøgler: {run.AddedCount} nye, {run.UpdatedCount} ændrede og {run.RemovedCount} fjernede." : null,
                Actor = run.Trigger.GetDisplayName(),
                Failed = run.Outcome == SyncRunOutcome.Failed
            });
        }

        var audit = await auditEntryRepository.SearchAsync(new SearchAuditEntriesDto { ServiceId = serviceId, PageSize = 100 }, cancellationToken);
        foreach (var entry in audit.Items)
        {
            entries.Add(new ServiceHistoryEntryDto
            {
                At = entry.OccurredAt.AsUtc(),
                Kind = ServiceHistoryEntryKind.Audit,
                Title = AuditActions.DisplayName(entry.Action) + (entry.TargetType is not null and not AuditTargets.Service && entry.TargetName is not null
                    ? $": {entry.TargetName}"
                    : string.Empty),
                Detail = entry.Changes ?? entry.Reason,
                Actor = entry.ActorName,
                Failed = entry.Result != AuditResult.Success,
                AuditEntryId = entry.Id
            });
        }

        return [.. entries.OrderByDescending(x => x.At).Take(HistoryCount)];
    }

    private NewIncidentEventDto Event(IncidentEventKind kind, string text, IncidentNoteDto note) => new()
    {
        At = Now(),
        Kind = kind,
        Text = text,
        Actor = note.Actor,
        ActorId = note.ActorId
    };

    private static AuditRecord Record(IncidentDto incident, string action, string? comment) => new()
    {
        Action = action,
        TargetType = AuditTargets.Incident,
        TargetId = incident.Id.ToString(),
        TargetName = $"I-{incident.Number} {incident.Title}",
        ServiceId = incident.ServiceId,
        ServiceName = incident.ServiceName,
        Environment = incident.Environment?.GetDisplayName(),
        Changes = string.IsNullOrEmpty(comment) ? null : $"Kommentar: {comment}"
    };

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;
}
