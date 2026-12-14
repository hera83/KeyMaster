using System.Text.Json;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Incidents.Dtos;
using keymaster.Repositories.AlarmRules.Dtos;
using keymaster.Repositories.Incidents.Dtos;
using keymaster.Repositories.MaintenanceWindows.Dtos;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;
using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Incidents;

/// <summary>
/// Alarmernes regler: hvilken regel gælder, hvornår et endpoint fejler eller er raskt, og tilstandsmaskinen, der åbner,
/// opdaterer og løser hændelser. Rene funktioner uden I/O, så de kan testes uden database (IncidentRulesTests).
/// </summary>
public static class IncidentRules
{
    /// <summary>Kontrollerne bag hver grænseflade i hændelsen Endpoint nede. TLS har sin egen hændelsestype.</summary>
    public static readonly IReadOnlyList<(MonitorInterface Interface, MonitorCheckKind[] Kinds)> EndpointInterfaces =
    [
        (MonitorInterface.KeyController, [MonitorCheckKind.KeyController]),
        (MonitorInterface.Rest, [MonitorCheckKind.RestHealth, MonitorCheckKind.RestSynthetic]),
        (MonitorInterface.Mcp, [MonitorCheckKind.McpProtocol, MonitorCheckKind.McpDiscovery, MonitorCheckKind.McpToolTest])
    ];

    /// <summary>Hændelsestyperne, der gælder én service. Overvågningen kører ikke gælder KeyMaster selv.</summary>
    public static readonly AlarmEventType[] ServiceEventTypes =
    [
        AlarmEventType.EndpointDown, AlarmEventType.MasterKeyRejected, AlarmEventType.CertificateExpiring,
        AlarmEventType.McpCatalogChanged, AlarmEventType.SyncFailing
    ];

    private const int MaxListedChanges = 5;

    /// <summary>Nøglen, der sikrer højst én aktiv hændelse pr. service og type (unikt filtreret indeks i databasen).</summary>
    public static string DedupKey(Guid? serviceId, AlarmEventType eventType) =>
        serviceId is { } id ? $"service:{id:N}:{eventType}" : $"global:{eventType}";

    /// <summary>
    /// Den mest specifikke regel: servicens egen, så miljøets og til sidst den for alle services. Også en slået-fra regel
    /// gælder, så en service kan undtages. Uden regler bruges standarden fra seederen.
    /// </summary>
    public static AlarmRuleDto ResolveRule(IReadOnlyCollection<AlarmRuleDto> rules, AlarmEventType eventType, Guid? serviceId, ServiceEnvironment? environment)
    {
        var ofType = rules.Where(x => x.EventType == eventType).ToList();
        return (serviceId is { } id ? ofType.FirstOrDefault(x => x.Scope == AlarmScope.Service && x.ServiceId == id) : null)
            ?? (environment is { } env ? ofType.FirstOrDefault(x => x.Scope == AlarmScope.Environment && x.Environment == env) : null)
            ?? ofType.FirstOrDefault(x => x.Scope == AlarmScope.All)
            ?? DefaultRule(eventType);
    }

    public static AlarmRuleDto DefaultRule(AlarmEventType eventType)
    {
        var rule = Data.Seeds.AlarmRuleSeeder.Defaults.First(x => x.EventType == eventType);
        return new AlarmRuleDto
        {
            Id = rule.Id,
            EventType = eventType,
            Scope = AlarmScope.All,
            Priority = rule.Priority,
            Enabled = true,
            FailureThreshold = rule.FailureThreshold,
            RecoveryThreshold = rule.RecoveryThreshold,
            EscalateAfterMinutes = rule.EscalateAfterMinutes,
            ThresholdDays = rule.ThresholdDays
        };
    }

    /// <summary>Er servicen (eller KeyMaster selv, når serviceId er null) omfattet af et aktivt vedligeholdelsesvindue?</summary>
    public static bool InMaintenance(IEnumerable<MaintenanceWindowDto> activeWindows, Guid? serviceId, ServiceEnvironment? environment) =>
        activeWindows.Any(x => x.Covers(serviceId, environment));

    public static bool IsDown(MonitorStatus status) =>
        status is MonitorStatus.Offline or MonitorStatus.Unauthorized or MonitorStatus.NotFound or MonitorStatus.ProtocolError;

    public static bool IsUp(MonitorStatus status) => status is MonitorStatus.Online or MonitorStatus.Degraded;

    // ---------- Signaler pr. hændelsestype ----------

    /// <summary>Endpoint nede: én signal pr. grænseflade (KeyController, REST og MCP).</summary>
    public static List<EndpointSignal> EndpointDownSignals(IReadOnlyCollection<MonitorCheckDto> checks, AlarmRuleDto rule) =>
        EndpointInterfaces.Select(x => Combine(x.Interface, x.Kinds.Select(kind => checks.FirstOrDefault(c => c.Kind == kind)), rule)).ToList();

    /// <summary>
    /// En grænseflade fejler, når én af dens kontroller fejler. Den er rask, når alle dens overvågede kontroller er raske, og
    /// ikke overvåget, når ingen af dem er.
    /// </summary>
    private static EndpointSignal Combine(MonitorInterface @interface, IEnumerable<MonitorCheckDto?> checks, AlarmRuleDto rule)
    {
        var states = checks.Select(check => (Check: check, State: DownState(check, rule))).ToList();
        var failing = states.Where(x => x.State == SignalState.Failing).Select(x => x.Check!).ToList();
        if (failing.Count > 0)
        {
            var worst = failing.OrderByDescending(x => Monitoring.MonitorRules.Severity(x.LastStatus!.Value)).First();
            var message = states.Count(x => x.State != SignalState.NotMonitored) > 1
                ? $"{worst.Kind.GetDisplayName()}: {worst.LastMessage}"
                : worst.LastMessage;
            return new EndpointSignal(@interface, SignalState.Failing, worst.LastStatus, worst.LastReason, message);
        }

        var monitored = states.Where(x => x.State != SignalState.NotMonitored).ToList();
        if (monitored.Count == 0)
        {
            return new EndpointSignal(@interface, SignalState.NotMonitored);
        }

        return monitored.All(x => x.State == SignalState.Healthy)
            ? new EndpointSignal(@interface, SignalState.Healthy, monitored[0].Check!.LastStatus)
            : new EndpointSignal(@interface, SignalState.Pending);
    }

    /// <summary>
    /// Én kontrols tilstand i hændelsen Endpoint nede. KeyController, der afviser Master Key, svarer og er derfor ikke nede:
    /// det er hændelsen Master Key afvist. En kontrol uden måling endnu tæller ikke med, så en ny eller sjældent kørt kontrol
    /// (fx REST-testen) ikke holder en hændelse åben, når grænsefladens andre kontroller er raske.
    /// </summary>
    public static SignalState DownState(MonitorCheckDto? check, AlarmRuleDto rule)
    {
        if (NotMonitored(check) || check!.LastStatus is not { } status)
        {
            return SignalState.NotMonitored;
        }

        if (check.Kind == MonitorCheckKind.KeyController && status == MonitorStatus.Unauthorized)
        {
            return SignalState.Healthy;
        }

        if (IsDown(status) && check.ConsecutiveFailures >= rule.FailureThreshold)
        {
            return SignalState.Failing;
        }

        return IsUp(status) && check.ConsecutiveSuccesses >= rule.RecoveryThreshold ? SignalState.Healthy : SignalState.Pending;
    }

    /// <summary>Master Key afvist: KeyController svarer 401 eller 403 mindst så mange gange i træk, som reglen kræver.</summary>
    public static EndpointSignal MasterKeySignal(MonitorCheckDto? check, AlarmRuleDto rule)
    {
        if (NotMonitored(check))
        {
            return new EndpointSignal(MonitorInterface.KeyController, SignalState.NotMonitored);
        }

        var status = check!.LastStatus;
        if (status == MonitorStatus.Unauthorized && check.ConsecutiveFailures >= rule.FailureThreshold)
        {
            return new EndpointSignal(MonitorInterface.KeyController, SignalState.Failing, status, check.LastReason, check.LastMessage);
        }

        return status is { } s && IsUp(s) && check.ConsecutiveSuccesses >= rule.RecoveryThreshold
            ? new EndpointSignal(MonitorInterface.KeyController, SignalState.Healthy, s)
            : new EndpointSignal(MonitorInterface.KeyController, SignalState.Pending);
    }

    /// <summary>
    /// TLS-certifikat: fejler, når certifikatet er udløbet eller ugyldigt, eller når det udløber inden for reglens antal dage.
    /// Kan certifikatet ikke hentes (fx forbindelsen fejler), er det hændelsen Endpoint nede.
    /// </summary>
    public static EndpointSignal CertificateSignal(MonitorCheckDto? check, AlarmRuleDto rule, DateTime now)
    {
        if (NotMonitored(check))
        {
            return new EndpointSignal(MonitorInterface.Tls, SignalState.NotMonitored);
        }

        if (check!.LastStatus is not { } status)
        {
            return new EndpointSignal(MonitorInterface.Tls, SignalState.Pending);
        }

        if (IsDown(status))
        {
            return check.LastReason is MonitorReason.CertificateExpired or MonitorReason.TlsFailure &&
                   check.ConsecutiveFailures >= rule.FailureThreshold
                ? new EndpointSignal(MonitorInterface.Tls, SignalState.Failing, status, check.LastReason, check.LastMessage)
                : new EndpointSignal(MonitorInterface.Tls, SignalState.Pending);
        }

        if (!IsUp(status) || check.CertificateNotAfter is not { } notAfter)
        {
            return new EndpointSignal(MonitorInterface.Tls, SignalState.Pending);
        }

        var thresholdDays = rule.ThresholdDays ?? MonitoringSettings.TlsWarningDays;
        var left = notAfter.AsUtc() - now;
        if (left < TimeSpan.FromDays(thresholdDays))
        {
            var days = Math.Max(0, (int)Math.Floor(left.TotalDays));
            return new EndpointSignal(MonitorInterface.Tls, SignalState.Failing, MonitorStatus.Degraded, MonitorReason.CertificateExpiring,
                $"Certifikatet udløber om {days} {(days == 1 ? "dag" : "dage")}. Reglen advarer {thresholdDays} dage før.");
        }

        return check.ConsecutiveSuccesses >= rule.RecoveryThreshold
            ? new EndpointSignal(MonitorInterface.Tls, SignalState.Healthy, status)
            : new EndpointSignal(MonitorInterface.Tls, SignalState.Pending);
    }

    /// <summary>
    /// MCP-katalog ændret: det seneste komplette katalog har ændringer med advarsel, som endnu ikke har givet en hændelse.
    /// Hændelsen er rask, når det seneste katalog er set så mange gange i træk, som reglen kræver (kataloget er stabilt igen).
    /// </summary>
    /// <param name="latestUsed">Det seneste katalog har allerede givet en hændelse (aktiv eller løst).</param>
    public static (EndpointSignal Signal, string? SourceRef) CatalogSignal(
        McpCatalogStateDto? state, bool mcpConfigured, IncidentDto? existing, bool latestUsed, AlarmRuleDto rule)
    {
        if (!mcpConfigured)
        {
            return (new EndpointSignal(MonitorInterface.Mcp, SignalState.NotMonitored), null);
        }

        if (state is null)
        {
            return (new EndpointSignal(MonitorInterface.Mcp, SignalState.Pending), null);
        }

        var sourceRef = state.SnapshotId.ToString("N");
        var stable = state.SeenCount >= rule.RecoveryThreshold;
        if (existing?.SourceRef == sourceRef)
        {
            var current = existing.Endpoints.FirstOrDefault(x => x.Interface == MonitorInterface.Mcp);
            return stable
                ? (new EndpointSignal(MonitorInterface.Mcp, SignalState.Healthy), sourceRef)
                : (new EndpointSignal(MonitorInterface.Mcp, SignalState.Failing, null, null, current?.Message ?? DescribeChanges(state.Warnings)), sourceRef);
        }

        if (state.Warnings.Count > 0 && !latestUsed)
        {
            return (new EndpointSignal(MonitorInterface.Mcp, SignalState.Failing, null, null, DescribeChanges(state.Warnings)), sourceRef);
        }

        return (new EndpointSignal(MonitorInterface.Mcp, stable ? SignalState.Healthy : SignalState.Pending), null);
    }

    public static string DescribeChanges(IReadOnlyCollection<McpCatalogChangeDto> changes)
    {
        var listed = changes.Take(MaxListedChanges)
            .Select(x => $"{x.ItemKind.GetDisplayName()} {x.ItemName}: {x.ChangeKind.GetDisplayName().ToLowerInvariant()}");
        var more = changes.Count > MaxListedChanges ? $" og {changes.Count - MaxListedChanges} flere" : string.Empty;
        return $"{changes.Count} {(changes.Count == 1 ? "ændring" : "ændringer")} med advarsel: {string.Join(", ", listed)}{more}.";
    }

    /// <summary>Synkronisering fejler: synkroniseringen af nøgler fejler mindst så mange gange i træk, som reglen kræver.</summary>
    public static EndpointSignal SyncSignal(ServiceDto service, AlarmRuleDto rule, string? lastError)
    {
        if (service.UrlFor(ServiceEndpointKind.KeyController) is null)
        {
            return new EndpointSignal(MonitorInterface.KeySync, SignalState.NotMonitored);
        }

        if (service.KeysSyncFailures >= rule.FailureThreshold)
        {
            return new EndpointSignal(MonitorInterface.KeySync, SignalState.Failing, null, null,
                $"Fejlet {service.KeysSyncFailures} gange i træk. {lastError}".Trim());
        }

        return service.KeysSyncSuccesses >= rule.RecoveryThreshold
            ? new EndpointSignal(MonitorInterface.KeySync, SignalState.Healthy)
            : new EndpointSignal(MonitorInterface.KeySync, SignalState.Pending);
    }

    /// <summary>Overvågningen kører ikke: intet hjerteslag inden for 90 sekunder. Har den aldrig kørt, vurderes intet.</summary>
    public static EndpointSignal WorkerSignal(DateTime? lastBeatAt, DateTime now)
    {
        if (lastBeatAt is not { } beatAt)
        {
            return new EndpointSignal(MonitorInterface.Worker, SignalState.Pending);
        }

        return MonitoringSettings.IsAlive(beatAt.AsUtc(), now)
            ? new EndpointSignal(MonitorInterface.Worker, SignalState.Healthy)
            : new EndpointSignal(MonitorInterface.Worker, SignalState.Failing, null, null,
                $"Overvågningen har ikke givet hjerteslag i {(int)MonitoringSettings.HeartbeatStaleAfter.TotalSeconds} sekunder. Målingerne er stoppet.");
    }

    private static bool NotMonitored(MonitorCheckDto? check) =>
        check is null || !check.Enabled || check.LastStatus == MonitorStatus.NotConfigured ||
        (check.LastStatus == MonitorStatus.Unknown && check.LastReason == MonitorReason.MissingCredential);

    // ---------- Tilstandsmaskinen ----------

    /// <summary>
    /// Den nye tilstand for en hændelse, eller null, når intet skal gemmes.
    /// - Ingen aktiv hændelse: en ny åbnes, når mindst ét endpoint fejler, og reglen er slået til.
    /// - Aktiv hændelse: endpoints, der fejler, tilføjes eller genaktiveres, raske endpoints bliver raske, og endpoints,
    ///   der ikke overvåges længere, markeres. Venter et endpoint (Pending), ændres det ikke. Fejler intet endpoint, er
    ///   hændelsen løst. Kvittering ændres aldrig her.
    /// - Notifikationer lægges i outboxen: ny hændelse (ikke under vedligeholdelse, så sendes den, når vinduet slutter, hvis
    ///   hændelsen stadig er aktiv), eskalering (åben, ikke kvitteret efter reglens minutter) og løst (kun når den nye
    ///   hændelse blev sendt).
    /// </summary>
    public static SaveIncidentDto? Evaluate(IncidentDto? existing, IncidentCandidate candidate, AlarmRuleDto rule, bool inMaintenance, DateTime now)
    {
        return existing is null
            ? Open(candidate, rule, inMaintenance, now)
            : Update(existing, candidate, rule, inMaintenance, now);
    }

    private static SaveIncidentDto? Open(IncidentCandidate candidate, AlarmRuleDto rule, bool inMaintenance, DateTime now)
    {
        var failing = candidate.Signals.Where(x => x.State == SignalState.Failing).ToList();
        if (!rule.Enabled || failing.Count == 0)
        {
            return null;
        }

        var dto = new SaveIncidentDto
        {
            ServiceId = candidate.ServiceId,
            EventType = candidate.EventType,
            Priority = rule.Priority,
            Status = IncidentStatus.Open,
            DedupKey = candidate.DedupKey,
            SourceRef = candidate.SourceRef,
            OpenedAt = now,
            LastChangedAt = now,
            Endpoints = failing.Select(x => new IncidentEndpointDto
            {
                Interface = x.Interface,
                State = IncidentEndpointState.Failing,
                Status = x.Status,
                Reason = x.Reason,
                Message = x.Message,
                FirstFailedAt = now,
                LastFailedAt = now
            }).ToList()
        };

        (dto.Title, dto.Summary) = Describe(candidate, dto.Endpoints, rule);
        AddEvent(dto, now, IncidentEventKind.Opened, $"Hændelsen er åbnet: {dto.Title}.");
        foreach (var endpoint in dto.Endpoints)
        {
            AddEvent(dto, now, IncidentEventKind.EndpointFailed, FailedText(endpoint));
        }

        if (inMaintenance)
        {
            dto.InMaintenance = true;
            AddEvent(dto, now, IncidentEventKind.Maintenance,
                "Servicen er i vedligeholdelse. Notifikationen er undertrykt, og målingerne fortsætter. Hændelsen vurderes igen, når vinduet slutter.");
        }
        else
        {
            Notify(dto, OutboxEventType.IncidentOpened, candidate, rule, now);
            dto.NotifiedOpenedAt = now;
        }

        return dto;
    }

    private static SaveIncidentDto? Update(IncidentDto existing, IncidentCandidate candidate, AlarmRuleDto rule, bool inMaintenance, DateTime now)
    {
        var dto = ToSave(existing);
        var changed = false;

        foreach (var signal in candidate.Signals)
        {
            var endpoint = dto.Endpoints.FirstOrDefault(x => x.Interface == signal.Interface);
            switch (signal.State)
            {
                case SignalState.Failing when endpoint is null:
                    endpoint = new IncidentEndpointDto
                    {
                        Interface = signal.Interface,
                        State = IncidentEndpointState.Failing,
                        Status = signal.Status,
                        Reason = signal.Reason,
                        Message = signal.Message,
                        FirstFailedAt = now,
                        LastFailedAt = now
                    };
                    dto.Endpoints.Add(endpoint);
                    AddEvent(dto, now, IncidentEventKind.EndpointFailed, FailedText(endpoint));
                    changed = true;
                    break;

                case SignalState.Failing when endpoint.State != IncidentEndpointState.Failing:
                    endpoint.State = IncidentEndpointState.Failing;
                    endpoint.Status = signal.Status;
                    endpoint.Reason = signal.Reason;
                    endpoint.Message = signal.Message;
                    endpoint.LastFailedAt = now;
                    endpoint.RecoveredAt = null;
                    AddEvent(dto, now, IncidentEventKind.EndpointFailed, FailedText(endpoint));
                    changed = true;
                    break;

                case SignalState.Failing when endpoint.Status != signal.Status || endpoint.Reason != signal.Reason || endpoint.Message != signal.Message:
                    endpoint.Status = signal.Status;
                    endpoint.Reason = signal.Reason;
                    endpoint.Message = signal.Message;
                    endpoint.LastFailedAt = now;
                    changed = true;
                    break;

                case SignalState.Healthy when endpoint?.State == IncidentEndpointState.Failing:
                    endpoint.State = IncidentEndpointState.Recovered;
                    endpoint.RecoveredAt = now;
                    AddEvent(dto, now, IncidentEventKind.EndpointRecovered,
                        $"{endpoint.Interface.GetDisplayName()} er rask igen ({rule.RecoveryThreshold} vellykkede målinger i træk).");
                    changed = true;
                    break;

                case SignalState.NotMonitored when endpoint?.State == IncidentEndpointState.Failing:
                    endpoint.State = IncidentEndpointState.NotMonitored;
                    endpoint.RecoveredAt = now;
                    AddEvent(dto, now, IncidentEventKind.EndpointNotMonitored,
                        $"{endpoint.Interface.GetDisplayName()} overvåges ikke længere og tæller ikke med i hændelsen.");
                    changed = true;
                    break;
            }
        }

        if (candidate.SourceRef is { } sourceRef && sourceRef != dto.SourceRef &&
            candidate.Signals.Any(x => x.State == SignalState.Failing))
        {
            dto.SourceRef = sourceRef;
            AddEvent(dto, now, IncidentEventKind.Updated, "Der er kommet nye ændringer med advarsel.");
            changed = true;
        }

        if (dto.Endpoints.All(x => x.State != IncidentEndpointState.Failing))
        {
            Resolve(dto, candidate, rule, now);
            return dto;
        }

        var (title, summary) = Describe(candidate, dto.Endpoints, rule);
        if (title != dto.Title || summary != dto.Summary)
        {
            dto.Title = title;
            dto.Summary = summary;
            changed = true;
        }

        if (dto.Priority != rule.Priority)
        {
            AddEvent(dto, now, IncidentEventKind.Updated,
                $"Prioriteten er ændret fra {dto.Priority.GetDisplayName()} til {rule.Priority.GetDisplayName()} af alarmreglen.");
            dto.Priority = rule.Priority;
            changed = true;
        }

        if (dto.InMaintenance != inMaintenance)
        {
            dto.InMaintenance = inMaintenance;
            AddEvent(dto, now, IncidentEventKind.Maintenance, inMaintenance
                ? "Servicen er gået i vedligeholdelse. Notifikationer undertrykkes, og målingerne fortsætter."
                : "Vedligeholdelsen er slut, og hændelsen er vurderet igen.");
            changed = true;
        }

        if (rule.Enabled && !inMaintenance && dto.NotifiedOpenedAt is null)
        {
            Notify(dto, OutboxEventType.IncidentOpened, candidate, rule, now);
            dto.NotifiedOpenedAt = now;
            changed = true;
        }

        if (rule.Enabled && !inMaintenance && dto.Status == IncidentStatus.Open && dto.EscalatedAt is null &&
            dto.NotifiedOpenedAt is { } notifiedAt && rule.EscalateAfterMinutes is { } minutes &&
            now - notifiedAt.AsUtc() >= TimeSpan.FromMinutes(minutes))
        {
            Notify(dto, OutboxEventType.IncidentEscalated, candidate, rule, now);
            dto.EscalatedAt = now;
            AddEvent(dto, now, IncidentEventKind.Escalated, $"Hændelsen er ikke kvitteret efter {minutes} minutter og er eskaleret.");
            changed = true;
        }

        if (!changed)
        {
            return null;
        }

        dto.LastChangedAt = now;
        return dto;
    }

    private static void Resolve(SaveIncidentDto dto, IncidentCandidate candidate, AlarmRuleDto rule, DateTime now)
    {
        dto.Status = IncidentStatus.Resolved;
        dto.ResolvedAt = now;
        dto.LastChangedAt = now;
        AddEvent(dto, now, IncidentEventKind.Resolved, dto.Endpoints.All(x => x.State == IncidentEndpointState.Recovered)
            ? "Hændelsen er løst: alle berørte endpoints er raske igen."
            : "Hændelsen er løst: ingen endpoints fejler længere.");

        if (dto.NotifiedOpenedAt is not null && dto.NotifiedResolvedAt is null)
        {
            Notify(dto, OutboxEventType.IncidentResolved, candidate, rule, now);
            dto.NotifiedResolvedAt = now;
        }
    }

    private static void Notify(SaveIncidentDto dto, OutboxEventType type, IncidentCandidate candidate, AlarmRuleDto rule, DateTime now)
    {
        dto.NewOutbox.Add(new NewOutboxEventDto { Type = type, OccurredAt = now, Payload = Payload(type, dto, candidate, rule, now) });
        if (type != OutboxEventType.IncidentEscalated)
        {
            AddEvent(dto, now, IncidentEventKind.Notified, type == OutboxEventType.IncidentOpened
                ? "Notifikation om hændelsen er lagt i kø."
                : "Notifikation om, at hændelsen er løst, er lagt i kø.");
        }
    }

    /// <summary>Outbox-hændelsens indhold som JSON. Notifikationerne (step 14) bygger mails ud fra det.</summary>
    public static string Payload(OutboxEventType type, SaveIncidentDto dto, IncidentCandidate candidate, AlarmRuleDto rule, DateTime now) =>
        JsonSerializer.Serialize(new
        {
            type = type.ToString(),
            eventType = dto.EventType.ToString(),
            priority = dto.Priority.ToString(),
            title = dto.Title,
            summary = dto.Summary,
            serviceId = dto.ServiceId,
            serviceName = candidate.ServiceName,
            environment = candidate.Environment?.ToString(),
            recipients = rule.Recipients,
            occurredAt = now
        });

    private static (string Title, string Summary) Describe(IncidentCandidate candidate, List<IncidentEndpointDto> endpoints, AlarmRuleDto rule)
    {
        var name = candidate.ServiceName ?? "KeyMaster";
        var failing = endpoints.Where(x => x.State == IncidentEndpointState.Failing).OrderBy(x => x.Interface).ToList();
        var title = candidate.EventType switch
        {
            AlarmEventType.EndpointDown =>
                failing.Count >= candidate.Signals.Count(x => x.State != SignalState.NotMonitored) && failing.Count > 0
                    ? $"{name} er utilgængelig"
                    : $"{name}: {JoinDanish(failing.Select(x => x.Interface.GetDisplayName()))} fejler",
            AlarmEventType.MasterKeyRejected => $"Master Key afvist på {name}",
            AlarmEventType.CertificateExpiring => failing.FirstOrDefault()?.Reason switch
            {
                MonitorReason.CertificateExpired => $"TLS-certifikatet på {name} er udløbet",
                MonitorReason.TlsFailure => $"TLS-certifikatet på {name} er ugyldigt",
                _ => $"TLS-certifikatet på {name} udløber snart"
            },
            AlarmEventType.McpCatalogChanged => $"MCP-kataloget på {name} er ændret",
            AlarmEventType.SyncFailing => $"Synkronisering af nøgler fejler på {name}",
            AlarmEventType.MonitoringNotRunning => "Overvågningen kører ikke",
            _ => $"{candidate.EventType.GetDisplayName()} på {name}"
        };

        var parts = failing.Select(x => x.Status is { } status
            ? $"{x.Interface.GetDisplayName()} ({status.GetDisplayName()}): {x.Message}"
            : $"{x.Interface.GetDisplayName()}: {x.Message}");
        var summary = string.Join(" · ", parts);
        if (candidate.EventType is AlarmEventType.EndpointDown or AlarmEventType.MasterKeyRejected)
        {
            summary += $" · {rule.FailureThreshold} fejl i træk";
        }

        return (title, summary);
    }

    private static string FailedText(IncidentEndpointDto endpoint) => endpoint.Status is { } status
        ? $"{endpoint.Interface.GetDisplayName()} fejler: {status.GetDisplayName()}. {endpoint.Message}".TrimEnd()
        : $"{endpoint.Interface.GetDisplayName()}: {endpoint.Message}".TrimEnd();

    private static string JoinDanish(IEnumerable<string> values)
    {
        var list = values.ToList();
        return list.Count <= 1 ? string.Join(string.Empty, list) : $"{string.Join(", ", list[..^1])} og {list[^1]}";
    }

    private static void AddEvent(SaveIncidentDto dto, DateTime now, IncidentEventKind kind, string text) =>
        dto.NewEvents.Add(new NewIncidentEventDto { At = now, Kind = kind, Text = text });

    /// <summary>Hændelsen som udgangspunkt for en ændring: samme felter og en kopi af endpoints.</summary>
    public static SaveIncidentDto ToSave(IncidentDto incident) => new()
    {
        Id = incident.Id,
        ServiceId = incident.ServiceId,
        EventType = incident.EventType,
        Priority = incident.Priority,
        Status = incident.Status,
        Title = incident.Title,
        Summary = incident.Summary,
        DedupKey = incident.DedupKey,
        SourceRef = incident.SourceRef,
        OpenedAt = incident.OpenedAt.AsUtc(),
        LastChangedAt = incident.LastChangedAt.AsUtc(),
        ResolvedAt = incident.ResolvedAt.AsUtc(),
        InMaintenance = incident.InMaintenance,
        NotifiedOpenedAt = incident.NotifiedOpenedAt.AsUtc(),
        EscalatedAt = incident.EscalatedAt.AsUtc(),
        NotifiedResolvedAt = incident.NotifiedResolvedAt.AsUtc(),
        Endpoints = incident.Endpoints.Select(x => new IncidentEndpointDto
        {
            Interface = x.Interface,
            State = x.State,
            Status = x.Status,
            Reason = x.Reason,
            Message = x.Message,
            FirstFailedAt = x.FirstFailedAt.AsUtc(),
            LastFailedAt = x.LastFailedAt.AsUtc(),
            RecoveredAt = x.RecoveredAt.AsUtc()
        }).ToList()
    };
}
