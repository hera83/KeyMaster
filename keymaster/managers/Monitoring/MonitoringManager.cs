using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Managers.Monitoring.Interfaces;
using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Repositories.MonitorChecks.Interfaces;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Repositories.WorkerHeartbeats.Interfaces;
using keymaster.Services.HttpMonitor;
using keymaster.Services.HttpMonitor.Interfaces;
using keymaster.Services.KeyController;
using keymaster.Services.KeyController.Interfaces;
using keymaster.Services.McpMonitor.Interfaces;
using keymaster.Repositories.McpCatalogSnapshots.Interfaces;
using keymaster.Repositories.McpToolTests.Interfaces;

namespace keymaster.Managers.Monitoring;

public partial class MonitoringManager(
    IMonitorCheckRepository checkRepository,
    IServiceRepository serviceRepository,
    ISecretRepository secretRepository,
    IWorkerHeartbeatRepository heartbeatRepository,
    IKeyControllerService keyControllerService,
    IHttpMonitorService httpMonitorService,
    IMcpMonitorService mcpMonitorService,
    IMcpCatalogSnapshotRepository catalogRepository,
    IMcpToolTestRepository toolTestRepository,
    IAuditTrail auditTrail,
    MonitoringSettings settings,
    WorkerSettings workerSettings,
    TimeProvider timeProvider,
    ILogger<MonitoringManager> logger) : IMonitoringManager
{
    /// <summary>Så mange timer bagud regnes aggregaterne højst igen i én kørsel.</summary>
    public const int MaxHoursPerRun = 48;

    public const int RecentResultCount = 50;

    /// <summary>
    /// De kontroller, der tæller med i tilgængeligheden. TLS kører kun én gang i døgnet, og MCP-kataloget og tool-testen
    /// måler indhold frem for tilgængelighed, så de tæller ikke.
    /// </summary>
    private static readonly MonitorCheckKind[] AvailabilityKinds =
        [MonitorCheckKind.KeyController, MonitorCheckKind.RestHealth, MonitorCheckKind.RestSynthetic, MonitorCheckKind.McpProtocol];

    public async Task<int> EnsureChecksAsync(int limit, CancellationToken cancellationToken = default)
    {
        var serviceIds = await checkRepository.GetServiceIdsMissingChecksAsync(MonitorDefaults.Kinds.Count, limit, cancellationToken);
        if (serviceIds.Count == 0)
        {
            return 0;
        }

        var now = Now();
        var services = await serviceRepository.GetManyAsync(serviceIds, cancellationToken);
        var checks = services.SelectMany(service => NewChecks(service, kind =>
            MonitorRules.FirstRun(now, MonitorDefaults.IntervalSeconds(kind), Random.Shared.NextDouble()))).ToList();
        return await checkRepository.AddMissingAsync(checks, cancellationToken);
    }

    public async Task<List<DueCheckDto>> GetDueAsync(int limit, CancellationToken cancellationToken = default)
    {
        var ids = await checkRepository.GetDueIdsAsync(Now(), limit, cancellationToken);
        List<DueCheckDto> checks = [];
        foreach (var id in ids)
        {
            if (await checkRepository.GetByIdAsync(id, cancellationToken) is { } check)
            {
                checks.Add(new DueCheckDto(check.Id, check.ServiceId));
            }
        }

        return checks;
    }

    public async Task<MonitorRunResultDto> RunAsync(Guid checkId, string owner, bool manual, CancellationToken cancellationToken = default)
    {
        var check = await checkRepository.GetByIdAsync(checkId, cancellationToken);
        if (check is null)
        {
            return new MonitorRunResultDto { Outcome = MonitorRunOutcome.Skipped };
        }

        var now = Now();
        var leaseUntil = now + TimeSpan.FromSeconds(check.TimeoutSeconds) + MonitoringSettings.LeaseMargin;
        if (!await checkRepository.TryClaimAsync(checkId, owner, now, leaseUntil, ignoreSchedule: manual, cancellationToken))
        {
            return new MonitorRunResultDto { Outcome = MonitorRunOutcome.Busy, Kind = check.Kind };
        }

        try
        {
            var service = await serviceRepository.GetByIdAsync(check.ServiceId, cancellationToken);
            if (service is null || service.Status != ServiceStatus.Active)
            {
                await checkRepository.ReleaseAsync(checkId, owner, CancellationToken.None);
                return new MonitorRunResultDto { Outcome = MonitorRunOutcome.Skipped, Kind = check.Kind };
            }

            var startedAt = Now();
            var toolTests = check.Kind == MonitorCheckKind.McpToolTest
                ? (await toolTestRepository.CountEnabledAsync([service.Id], cancellationToken)).GetValueOrDefault(service.Id)
                : 0;
            var target = MonitorTargets.Resolve(service, check.Kind, check.Path, toolTests);
            var measurement = target.Url is null
                ? new Measurement(new MonitorEvaluation(MonitorStatus.NotConfigured, MonitorReason.None, target.Missing ?? "Ikke konfigureret."))
                : await MeasureAsync(service, check, target, cancellationToken);
            var evaluation = measurement.Evaluation;

            var completed = await checkRepository.CompleteAsync(checkId, owner, new CompleteMonitorCheckDto
            {
                StartedAt = startedAt,
                DurationMs = measurement.DurationMs,
                Status = evaluation.Status,
                Reason = evaluation.Reason,
                HttpStatus = measurement.HttpStatus,
                Message = SecretRedactor.Redact(evaluation.Message),
                ProtocolVersion = measurement.Protocol,
                CertificateNotAfter = measurement.CertificateNotAfter,
                Manual = manual,
                NextRunAt = manual
                    ? check.NextRunAt
                    : MonitorRules.NextRun(check.NextRunAt.AsUtc(), check.IntervalSeconds, Now(), Random.Shared.NextDouble()),
                Record = evaluation.Status != MonitorStatus.NotConfigured,
                IsUp = evaluation.IsUp,
                IsDown = evaluation.IsDown
            }, CancellationToken.None);

            if (!completed)
            {
                logger.LogWarning("Monitor check {CheckId} lost its lease before the result was saved", checkId);
                return new MonitorRunResultDto { Outcome = MonitorRunOutcome.LeaseLost, Kind = check.Kind };
            }

            return new MonitorRunResultDto { Outcome = MonitorRunOutcome.Ran, Kind = check.Kind, Evaluation = evaluation };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await checkRepository.ReleaseAsync(checkId, owner, CancellationToken.None);
            return new MonitorRunResultDto { Outcome = MonitorRunOutcome.Cancelled, Kind = check.Kind };
        }
    }

    private sealed record Measurement(
        MonitorEvaluation Evaluation, long DurationMs = 0, int? HttpStatus = null, string? Protocol = null, DateTime? CertificateNotAfter = null);

    /// <summary>Kalder servicen. Fejl i KeyMaster selv (fx secret store) bliver til Ukendt og tæller aldrig som succes.</summary>
    private async Task<Measurement> MeasureAsync(ServiceDto service, MonitorCheckDto check, MonitorTarget target, CancellationToken cancellationToken)
    {
        var url = target.Url!;
        var timeout = TimeSpan.FromSeconds(check.TimeoutSeconds);
        try
        {
            switch (check.Kind)
            {
                case MonitorCheckKind.KeyController:
                {
                    var masterKey = await RevealAsync(service, ServiceCredentialPurpose.Master, cancellationToken);
                    if (masterKey is null)
                    {
                        return new Measurement(new(MonitorStatus.Unknown, MonitorReason.MissingCredential,
                            "Servicen har ingen Master Key i secret store. Gem den med Skift Master Key."));
                    }

                    var result = await keyControllerService.ValidateAsync(new KeyControllerConnection(url, masterKey, timeout), cancellationToken);
                    return new Measurement(MonitorRules.EvaluateKeyController(result, check.DegradedThresholdMs),
                        (long)result.Duration.TotalMilliseconds, result.StatusCode);
                }

                case MonitorCheckKind.RestHealth:
                case MonitorCheckKind.RestSynthetic:
                {
                    string? apiKey = null;
                    if (target.NeedsMonitorKey)
                    {
                        apiKey = await RevealAsync(service, ServiceCredentialPurpose.Monitor, cancellationToken);
                        if (apiKey is null)
                        {
                            return new Measurement(new(MonitorStatus.Unknown, MonitorReason.MissingCredential,
                                "Servicen har ingen overvågningsnøgle. Opret den på fanen API-nøgler."));
                        }
                    }

                    var result = await httpMonitorService.GetAsync(new HttpProbeRequest(url, timeout, apiKey), cancellationToken);
                    return new Measurement(MonitorRules.EvaluateHttp(result, check.ExpectedStatus ?? 200, check.DegradedThresholdMs),
                        (long)result.Duration.TotalMilliseconds, result.StatusCode, result.HttpVersion);
                }

                case MonitorCheckKind.Tls:
                {
                    var result = await httpMonitorService.InspectCertificateAsync(url, timeout, cancellationToken);
                    return new Measurement(MonitorRules.EvaluateTls(result, Now()),
                        (long)result.Duration.TotalMilliseconds, null, result.Protocol, result.NotAfterUtc);
                }

                case MonitorCheckKind.McpProtocol:
                case MonitorCheckKind.McpDiscovery:
                case MonitorCheckKind.McpToolTest:
                {
                    var apiKey = await RevealAsync(service, ServiceCredentialPurpose.Monitor, cancellationToken);
                    if (apiKey is null)
                    {
                        return new Measurement(new(MonitorStatus.Unknown, MonitorReason.MissingCredential,
                            "Servicen har ingen overvågningsnøgle. Opret den på fanen API-nøgler."));
                    }

                    return await MeasureMcpAsync(service, check, url, apiKey, cancellationToken);
                }

                default:
                    return new Measurement(new(MonitorStatus.Unknown, MonitorReason.CheckFailed, "Ukendt kontrol."));
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Monitor check {CheckId} ({Kind}) failed in KeyMaster", check.Id, check.Kind);
            return new Measurement(new(MonitorStatus.Unknown, MonitorReason.CheckFailed, "Kontrollen fejlede i KeyMaster. Se loggen for detaljer."));
        }
    }

    private async Task<string?> RevealAsync(ServiceDto service, ServiceCredentialPurpose purpose, CancellationToken cancellationToken)
    {
        var credential = service.CredentialFor(purpose);
        var value = credential is null ? null : await secretRepository.RevealAsync(credential.SecretId, cancellationToken);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    public async Task<RunChecksResultDto> RunNowAsync(Guid serviceId, IReadOnlyCollection<MonitorCheckKind>? kinds = null, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
        {
            return new RunChecksResultDto { Result = RunChecksResult.NotFound };
        }

        if (service.Status != ServiceStatus.Active)
        {
            return new RunChecksResultDto { Result = RunChecksResult.NotActive };
        }

        var checks = await EnsureForServiceAsync(service, cancellationToken);
        var owner = $"manual:{Guid.NewGuid():N}";
        List<MonitorRunResultDto> runs = [];
        var busy = 0;
        foreach (var check in checks.Where(x => x.Enabled && (kinds is null || kinds.Contains(x.Kind))))
        {
            var run = await RunAsync(check.Id, owner, manual: true, cancellationToken);
            if (run.Outcome == MonitorRunOutcome.Ran)
            {
                runs.Add(run);
            }
            else if (run.Outcome == MonitorRunOutcome.Busy)
            {
                busy++;
            }
        }

        if (runs.Count == 0)
        {
            return new RunChecksResultDto { Result = busy > 0 ? RunChecksResult.Busy : RunChecksResult.Success, BusyCount = busy };
        }

        var summary = string.Join(", ", runs.Select(x => $"{x.Kind!.Value.GetDisplayName()}: {x.Evaluation!.Status.GetDisplayName()}"));
        await auditTrail.RecordAsync(Record(service, AuditActions.MonitorChecksRun,
            runs.Any(x => x.Evaluation!.IsDown) ? AuditResult.Failure : AuditResult.Success, summary), cancellationToken);

        return new RunChecksResultDto { Result = RunChecksResult.Success, Runs = runs, BusyCount = busy };
    }

    /// <summary>Servicens kontroller. Mangler nogen, oprettes de først, så Kør test nu og indstillingerne altid har dem.</summary>
    private async Task<List<MonitorCheckDto>> EnsureForServiceAsync(ServiceDto service, CancellationToken cancellationToken)
    {
        var checks = await checkRepository.GetByServiceAsync(service.Id, cancellationToken);
        if (checks.Count >= MonitorDefaults.Kinds.Count)
        {
            return checks;
        }

        var now = Now();
        await checkRepository.AddMissingAsync(NewChecks(service, _ => now).ToList(), cancellationToken);
        return await checkRepository.GetByServiceAsync(service.Id, cancellationToken);
    }

    private static IEnumerable<NewMonitorCheckDto> NewChecks(ServiceDto service, Func<MonitorCheckKind, DateTime> nextRunAt) =>
        MonitorDefaults.Kinds.Select(kind =>
        {
            var endpointKind = MonitorDefaults.EndpointKind(kind);
            var endpoint = endpointKind is null ? null : service.Endpoints.FirstOrDefault(x => x.Kind == endpointKind);
            return MonitorDefaults.Create(service.Id, kind, nextRunAt(kind), endpoint?.TimeoutSeconds, endpoint?.ExpectedStatus);
        });

    public async Task BeatAsync(string instance, DateTime startedAt, CancellationToken cancellationToken = default) =>
        await heartbeatRepository.BeatAsync(MonitoringSettings.HeartbeatName, instance, startedAt, Now(), cancellationToken);

    public async Task<WorkerStatusDto> GetWorkerStatusAsync(CancellationToken cancellationToken = default)
    {
        var beat = await heartbeatRepository.GetAsync(MonitoringSettings.HeartbeatName, cancellationToken);
        var beatAt = beat?.BeatAt.AsUtc();
        return new WorkerStatusDto
        {
            RunsHere = workerSettings.Enabled,
            IsAlive = MonitoringSettings.IsAlive(beatAt, Now()),
            LastBeatAt = beatAt,
            StartedAt = beat?.StartedAt.AsUtc(),
            Instance = beat?.Instance
        };
    }

    public async Task<MonitoringOverviewDto> GetOverviewAsync(MonitoringOverviewQueryDto query, CancellationToken cancellationToken = default)
    {
        var now = Now();
        var ids = await serviceRepository.GetVisibleIdsAsync(query.Access, cancellationToken);
        var services = await serviceRepository.GetManyAsync(ids, cancellationToken);
        var checksByService = (await checkRepository.GetByServicesAsync(ids, cancellationToken)).ToLookup(x => x.ServiceId);
        var toolTests = await toolTestRepository.CountEnabledAsync(ids, cancellationToken);
        var statuses = services.ToDictionary(x => x.Id, x => Interfaces(x, checksByService[x.Id].ToList(), toolTests.GetValueOrDefault(x.Id), now));
        var stale = services.Count(service => service.Status == ServiceStatus.Active && checksByService[service.Id].Any(check =>
            check.Enabled && check.LastRunAt is { } lastRunAt && check.LastStatus is not (null or MonitorStatus.NotConfigured) &&
            MonitorRules.IsStale(lastRunAt.AsUtc(), check.IntervalSeconds, check.TimeoutSeconds, now)));

        var filtered = services.AsEnumerable();
        if (query.Environment is { } environment)
        {
            filtered = filtered.Where(x => x.Environment == environment);
        }

        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            var text = query.Text.Trim();
            filtered = filtered.Where(x =>
                x.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                (x.Description?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (x.Group?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (x.OwnerName?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false) ||
                x.Endpoints.Any(e => e.Url.Contains(text, StringComparison.OrdinalIgnoreCase)));
        }

        if (query.Status is { } status)
        {
            filtered = filtered.Where(x => statuses[x.Id].Overall.Status == status);
        }

        // De værste først, så det, der kræver handling, står øverst.
        var ordered = filtered
            .OrderByDescending(x => MonitorRules.Severity(statuses[x.Id].Overall.Status))
            .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.Environment)
            .ToList();

        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var page = Math.Max(1, query.Page);
        var pageItems = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var firstHour = HourStart(now).AddHours(-23);
        var aggregatesByService = (await checkRepository.GetAggregatesAsync(
            pageItems.Select(x => x.Id).ToList(), MonitorPeriod.Hour, firstHour, cancellationToken)).ToLookup(x => x.ServiceId);

        return new MonitoringOverviewDto
        {
            Items = pageItems.Select(service =>
            {
                var hours = Bars(aggregatesByService[service.Id], firstHour, 24, TimeSpan.FromHours(1));
                return new MonitoringOverviewItemDto
                {
                    ServiceId = service.Id,
                    Name = service.Name,
                    Environment = service.Environment,
                    Group = service.Group,
                    OwnerName = service.OwnerName,
                    ServiceStatus = service.Status,
                    Interfaces = statuses[service.Id],
                    Hours = hours,
                    Availability24h = Availability(hours)
                };
            }).ToList(),
            TotalCount = ordered.Count,
            Page = page,
            PageSize = pageSize,
            Counts = statuses.Values.GroupBy(x => x.Overall.Status).ToDictionary(x => x.Key, x => x.Count()),
            ServiceCount = services.Count,
            StaleCount = stale,
            Worker = await GetWorkerStatusAsync(cancellationToken)
        };
    }

    public async Task<ServiceMonitoringDto?> GetServiceMonitoringAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
        {
            return null;
        }

        var now = Now();
        var checks = await checkRepository.GetByServiceAsync(serviceId, cancellationToken);
        var toolTests = (await toolTestRepository.CountEnabledAsync([serviceId], cancellationToken)).GetValueOrDefault(serviceId);
        var firstHour = HourStart(now).AddHours(-23);
        var firstDay = DayStart(now).AddDays(-29);
        var hourAggregates = await checkRepository.GetAggregatesAsync([serviceId], MonitorPeriod.Hour, firstHour, cancellationToken);
        var dayAggregates = await checkRepository.GetAggregatesAsync([serviceId], MonitorPeriod.Day, firstDay, cancellationToken);
        var hours = Bars(hourAggregates, firstHour, 24, TimeSpan.FromHours(1));
        var days = Bars(dayAggregates, firstDay, 30, TimeSpan.FromDays(1));
        var upRows = hourAggregates.Where(x => AvailabilityKinds.Contains(x.Kind)).ToList();
        var upCount = upRows.Sum(x => x.Online + x.Degraded);

        return new ServiceMonitoringDto
        {
            Service = service,
            Checks = CheckStatuses(service, checks, toolTests, now),
            Interfaces = Interfaces(service, checks, toolTests, now),
            Hours = hours,
            Availability24h = Availability(hours),
            Availability30d = Availability(days),
            AverageDurationMs24h = upCount == 0 ? null : upRows.Sum(x => x.SuccessDurationMsSum) / upCount,
            RecentResults = await checkRepository.GetRecentResultsAsync(serviceId, null, RecentResultCount, cancellationToken),
            Worker = await GetWorkerStatusAsync(cancellationToken)
        };
    }

    public async Task<Dictionary<Guid, InterfaceStatusDto>> GetInterfaceStatusesAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default)
    {
        if (serviceIds.Count == 0)
        {
            return [];
        }

        var now = Now();
        var services = await serviceRepository.GetManyAsync(serviceIds, cancellationToken);
        var checks = (await checkRepository.GetByServicesAsync(serviceIds, cancellationToken)).ToLookup(x => x.ServiceId);
        var toolTests = await toolTestRepository.CountEnabledAsync(serviceIds, cancellationToken);
        return services.ToDictionary(x => x.Id, x => Interfaces(x, checks[x.Id].ToList(), toolTests.GetValueOrDefault(x.Id), now));
    }

    public async Task<UpdateCheckSettingsResultDto> UpdateCheckSettingsAsync(
        Guid serviceId, MonitorCheckKind kind, MonitorCheckSettingsDto settings, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
        {
            return new UpdateCheckSettingsResultDto { Result = UpdateCheckSettingsResult.NotFound };
        }

        var check = (await EnsureForServiceAsync(service, cancellationToken)).FirstOrDefault(x => x.Kind == kind);
        if (check is null)
        {
            return new UpdateCheckSettingsResultDto { Result = UpdateCheckSettingsResult.NotFound };
        }

        // Felter, kontrollen ikke bruger, beholder deres værdi.
        var normalized = new MonitorCheckSettingsDto
        {
            Enabled = settings.Enabled,
            IntervalSeconds = settings.IntervalSeconds,
            TimeoutSeconds = settings.TimeoutSeconds,
            ExpectedStatus = MonitorDefaults.UsesExpectedStatus(kind) ? settings.ExpectedStatus : check.ExpectedStatus,
            DegradedThresholdMs = MonitorDefaults.UsesDegradedThreshold(kind) ? settings.DegradedThresholdMs : check.DegradedThresholdMs,
            Path = kind == MonitorCheckKind.RestSynthetic ? (string.IsNullOrWhiteSpace(settings.Path) ? null : settings.Path.Trim()) : check.Path
        };

        var errors = MonitorDefaults.Validate(kind, normalized);
        if (errors.Count > 0)
        {
            return new UpdateCheckSettingsResultDto { Result = UpdateCheckSettingsResult.Invalid, Errors = errors };
        }

        var changes = AuditChanges.Describe(
            ("Overvåges", AuditChanges.YesNo(check.Enabled), AuditChanges.YesNo(normalized.Enabled)),
            ("Interval (sekunder)", check.IntervalSeconds.ToString(), normalized.IntervalSeconds.ToString()),
            ("Timeout (sekunder)", check.TimeoutSeconds.ToString(), normalized.TimeoutSeconds.ToString()),
            ("Forventet status", check.ExpectedStatus?.ToString(), normalized.ExpectedStatus?.ToString()),
            ("Grænse for langsomt svar (ms)", check.DegradedThresholdMs.ToString(), normalized.DegradedThresholdMs.ToString()),
            ("Sti", check.Path, normalized.Path));
        if (changes is null)
        {
            return new UpdateCheckSettingsResultDto { Result = UpdateCheckSettingsResult.Unchanged };
        }

        // Nye indstillinger måles ved næste tik i stedet for at vente et helt interval.
        await checkRepository.UpdateSettingsAsync(check.Id, normalized, Now(), cancellationToken);
        await auditTrail.RecordAsync(Record(service, AuditActions.MonitorSettingsChanged, AuditResult.Success,
            $"{kind.GetDisplayName()}: {changes}"), cancellationToken);
        return new UpdateCheckSettingsResultDto { Result = UpdateCheckSettingsResult.Success };
    }

    public async Task<RetentionResultDto> AggregateAndCleanAsync(CancellationToken cancellationToken = default)
    {
        var now = Now();
        var currentHour = HourStart(now);
        DateTime? from = (await checkRepository.GetLatestAggregateStartAsync(MonitorPeriod.Hour, cancellationToken))?.AsUtc();
        if (from is null && await checkRepository.GetEarliestResultAtAsync(cancellationToken) is { } earliest)
        {
            from = HourStart(earliest.AsUtc());
        }

        var hoursAggregated = 0;
        SortedSet<DateTime> days = [];
        if (from is { } start)
        {
            // Den seneste time kan have været ufærdig ved sidste kørsel, så den regnes igen. Højst MaxHoursPerRun timer bagud.
            var oldest = currentHour.AddHours(-(MaxHoursPerRun - 1));
            for (var hour = start < oldest ? oldest : start; hour <= currentHour; hour = hour.AddHours(1))
            {
                var hourAggregates = await checkRepository.SummarizeHourAsync(hour, cancellationToken);
                await checkRepository.ReplaceAggregatesAsync(MonitorPeriod.Hour, hour, hourAggregates, cancellationToken);
                days.Add(DayStart(hour));
                hoursAggregated++;
            }

            foreach (var day in days)
            {
                var dayAggregates = await checkRepository.SummarizeDayAsync(day, cancellationToken);
                await checkRepository.ReplaceAggregatesAsync(MonitorPeriod.Day, day, dayAggregates, cancellationToken);
            }
        }

        var rawBefore = now.AddDays(-settings.RawRetentionDays);
        var resultsDeleted = await checkRepository.DeleteResultsBeforeAsync(rawBefore, cancellationToken);
        var aggregatesDeleted =
            await checkRepository.DeleteAggregatesBeforeAsync(MonitorPeriod.Hour, rawBefore, cancellationToken) +
            await checkRepository.DeleteAggregatesBeforeAsync(MonitorPeriod.Day, now.AddDays(-settings.AggregateRetentionDays), cancellationToken);

        return new RetentionResultDto
        {
            HoursAggregated = hoursAggregated,
            DaysAggregated = days.Count,
            ResultsDeleted = resultsDeleted,
            AggregatesDeleted = aggregatesDeleted
        };
    }

    private static List<CheckStatusDto> CheckStatuses(ServiceDto service, List<MonitorCheckDto> checks, int toolTests, DateTime now)
    {
        var hasMonitorKey = service.CredentialFor(ServiceCredentialPurpose.Monitor) is not null;
        return MonitorDefaults.Kinds.Select(kind =>
        {
            var check = checks.FirstOrDefault(x => x.Kind == kind);
            var target = MonitorTargets.Resolve(service, kind, check?.Path, toolTests);
            return new CheckStatusDto
            {
                Kind = kind,
                Check = check,
                Display = MonitorRules.Display(service.Status, check, target, now),
                TargetUrl = target.Url?.GetLeftPart(UriPartial.Path),
                HasMonitorKey = hasMonitorKey
            };
        }).ToList();
    }

    private static InterfaceStatusDto Interfaces(ServiceDto service, List<MonitorCheckDto> checks, int toolTests, DateTime now)
    {
        var statuses = CheckStatuses(service, checks, toolTests, now).ToDictionary(x => x.Kind, x => x.Display);
        var rest = MonitorRules.Worst(statuses[MonitorCheckKind.RestHealth], statuses[MonitorCheckKind.RestSynthetic]);
        var mcp = MonitorRules.Worst(statuses[MonitorCheckKind.McpProtocol], statuses[MonitorCheckKind.McpDiscovery], statuses[MonitorCheckKind.McpToolTest]);

        return new InterfaceStatusDto
        {
            ServiceId = service.Id,
            KeyController = statuses[MonitorCheckKind.KeyController],
            Rest = rest,
            Mcp = mcp,
            Tls = statuses[MonitorCheckKind.Tls],
            Overall = MonitorRules.Worst(statuses[MonitorCheckKind.KeyController], rest, mcp, statuses[MonitorCheckKind.Tls]),
            CertificateNotAfter = checks.FirstOrDefault(x => x.Kind == MonitorCheckKind.Tls)?.CertificateNotAfter?.AsUtc()
        };
    }

    private static List<AvailabilityBarDto> Bars(IEnumerable<MonitorAggregateDto> aggregates, DateTime first, int count, TimeSpan step)
    {
        var byStart = aggregates
            .Where(x => AvailabilityKinds.Contains(x.Kind))
            .GroupBy(x => x.PeriodStart.AsUtc())
            .ToDictionary(x => x.Key, x => x.ToList());

        return Enumerable.Range(0, count).Select(i =>
        {
            var start = first + step * i;
            var rows = byStart.GetValueOrDefault(start) ?? [];
            return new AvailabilityBarDto
            {
                Start = start,
                Total = rows.Sum(x => x.Total),
                Up = rows.Sum(x => x.Online + x.Degraded),
                Failed = rows.Sum(x => x.Failed),
                Unknown = rows.Sum(x => x.Unknown)
            };
        }).ToList();
    }

    private static double? Availability(List<AvailabilityBarDto> bars)
    {
        var up = bars.Sum(x => x.Up);
        var failed = bars.Sum(x => x.Failed);
        return up + failed == 0 ? null : 100.0 * up / (up + failed);
    }

    private static DateTime HourStart(DateTime value) => new(value.Year, value.Month, value.Day, value.Hour, 0, 0, DateTimeKind.Utc);

    private static DateTime DayStart(DateTime value) => new(value.Year, value.Month, value.Day, 0, 0, 0, DateTimeKind.Utc);

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;

    private static AuditRecord Record(ServiceDto service, string action, AuditResult result, string changes) => new()
    {
        Action = action,
        Result = result,
        TargetType = AuditTargets.Service,
        TargetId = service.Id.ToString(),
        TargetName = $"{service.Name} ({service.Environment.GetDisplayName()})",
        ServiceId = service.Id,
        ServiceName = service.Name,
        Environment = service.Environment.GetDisplayName(),
        Changes = changes
    };
}
