using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Dashboard.Dtos;
using keymaster.Managers.Dashboard.Interfaces;
using keymaster.Managers.Monitoring;
using keymaster.Repositories.Consumers.Interfaces;
using keymaster.Repositories.Incidents.Dtos;
using keymaster.Repositories.Incidents.Interfaces;
using keymaster.Repositories.McpToolTests.Interfaces;
using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Repositories.MonitorChecks.Interfaces;
using keymaster.Repositories.NotificationJobs.Dtos;
using keymaster.Repositories.NotificationJobs.Interfaces;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.RemoteKeys.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Repositories.SmtpConfigurations.Interfaces;
using keymaster.Repositories.WorkerHeartbeats.Interfaces;

namespace keymaster.Managers.Dashboard;

public class DashboardManager(
    IServiceRepository serviceRepository,
    IMonitorCheckRepository checkRepository,
    IMcpToolTestRepository toolTestRepository,
    IRemoteKeyRepository remoteKeyRepository,
    IIncidentRepository incidentRepository,
    INotificationJobRepository notificationJobRepository,
    ISmtpConfigurationRepository smtpConfigurationRepository,
    IConsumerRepository consumerRepository,
    IWorkerHeartbeatRepository heartbeatRepository,
    TimeProvider timeProvider) : IDashboardManager
{
    public const int DefaultExpiryWindowDays = 30;
    public const int MaxExpiryWindowDays = 365;

    /// <summary>Så mange services viser tabellen (de værste først). Resten står på listen Services.</summary>
    public const int ServiceTableLimit = 10;

    /// <summary>Så mange hændelser, udløb og mails viser listerne.</summary>
    public const int ListLimit = 5;

    public const int SearchLimit = 8;
    public const int SearchMinLength = 2;
    public const int SearchMaxLength = 100;

    public async Task<DashboardDto> GetAsync(DashboardQueryDto query, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var filtered = query.Environment is not null || !string.IsNullOrWhiteSpace(query.Group);

        // Services med adgang (uden arkiverede), derefter filtrene.
        var visibleIds = await serviceRepository.GetVisibleIdsAsync(query.Access, cancellationToken);
        var services = (await serviceRepository.GetManyAsync(visibleIds, cancellationToken))
            .Where(x => x.Status != ServiceStatus.Archived)
            .Where(x => query.Environment is null || x.Environment == query.Environment)
            .Where(x => string.IsNullOrWhiteSpace(query.Group) || string.Equals(x.Group, query.Group.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
        var ids = services.Select(x => x.Id).ToList();

        // Uden filter bruges brugerens adgang direkte, så tallene er de samme som på listerne. Med filter kun de valgte services.
        var keyAccess = filtered ? new ServiceAccessDto { ServiceIds = ids } : query.Access;
        List<Guid>? scopedIds = filtered || !query.Access.AllServices ? ids : null;

        var checksByService = (await checkRepository.GetByServicesAsync(ids, cancellationToken)).ToLookup(x => x.ServiceId);
        var toolTests = await toolTestRepository.CountEnabledAsync(ids, cancellationToken);
        var activeKeys = await remoteKeyRepository.CountActiveByServiceAsync(ids, now, cancellationToken);

        var rows = services.Select(service =>
        {
            var checks = checksByService[service.Id].ToList();
            var testCount = toolTests.GetValueOrDefault(service.Id);
            var statuses = MonitorStatusBuilder.CheckStatuses(service, checks, testCount, now);
            var restHealth = statuses.First(x => x.Kind == MonitorCheckKind.RestHealth);
            return new DashboardServiceDto
            {
                Id = service.Id,
                Name = service.Name,
                Description = service.Description,
                Environment = service.Environment,
                Group = service.Group,
                Status = service.Status,
                Interfaces = MonitorStatusBuilder.Interfaces(service, checks, testCount, now),
                LastCheckedAt = checks.Where(HasMeasurement).Select(x => x.LastRunAt?.AsUtc()).Max(),
                RestDurationMs = restHealth.Display.IsUp ? restHealth.Check?.LastDurationMs : null,
                ActiveKeys = activeKeys.GetValueOrDefault(service.Id),
                MonitoringStale = service.Status == ServiceStatus.Active && checks.Any(check => check.Enabled && HasMeasurement(check) &&
                    MonitorRules.IsStale(check.LastRunAt!.Value.AsUtc(), check.IntervalSeconds, check.TimeoutSeconds, now)),
                KeysStale = service.Status == ServiceStatus.Active && service.KeysStale
            };
        }).ToList();

        var expiring = await remoteKeyRepository.SearchAsync(new SearchRemoteKeysDto
        {
            Access = keyAccess,
            Status = KeyStatus.Active,
            ExpiresBefore = now.AddDays(Math.Clamp(query.ExpiryWindowDays, 1, MaxExpiryWindowDays)),
            Now = now,
            PageSize = ListLimit
        }, cancellationToken);

        var incidentCounts = await incidentRepository.CountAsync(scopedIds, !filtered, now, cancellationToken);
        var incidents = await incidentRepository.SearchAsync(new SearchIncidentsDto
        {
            VisibleServiceIds = scopedIds,
            IncludeGlobal = !filtered,
            Statuses = [IncidentStatus.Open, IncidentStatus.Acknowledged],
            PageSize = ListLimit
        }, cancellationToken);

        var (first, _, _) = DashboardCharts.Buckets(query.Period, now);
        var aggregates = ids.Count == 0
            ? []
            : await checkRepository.GetAggregatesAsync(ids, DashboardCharts.SourcePeriod(query.Period), first, cancellationToken);

        var beat = await heartbeatRepository.GetAsync(MonitoringSettings.HeartbeatName, cancellationToken);
        var beatAt = beat?.BeatAt.AsUtc();

        return new DashboardDto
        {
            GeneratedAt = now,
            ServiceCount = rows.Count,
            FailingServiceCount = rows.Count(x => x.Interfaces.Overall.IsDown),
            StaleServiceCount = rows.Count(x => x.MonitoringStale),
            KeysStaleServiceCount = rows.Count(x => x.KeysStale),
            ActiveKeyCount = rows.Sum(x => x.ActiveKeys),
            ActiveIncidentCount = incidentCounts.Open + incidentCounts.Acknowledged,
            UnacknowledgedIncidentCount = incidentCounts.Open,
            ExpiringKeyCount = expiring.TotalCount,
            ExpiryWindowDays = Math.Clamp(query.ExpiryWindowDays, 1, MaxExpiryWindowDays),
            Services = rows
                .OrderByDescending(x => MonitorRules.Severity(x.Interfaces.Overall.Status))
                .ThenByDescending(x => x.MonitoringStale || x.KeysStale)
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.Environment)
                .Take(ServiceTableLimit)
                .ToList(),
            Chart = DashboardCharts.Build(query.Period, now, aggregates),
            RecentIncidents = incidents.Items,
            UpcomingExpiries = expiring.Items,
            Mail = query.IncludeMail ? await GetMailAsync(scopedIds, cancellationToken) : null,
            Groups = (await serviceRepository.GetFilterOptionsAsync(query.Access, cancellationToken)).Groups,
            MonitorAlive = MonitoringSettings.IsAlive(beatAt, now),
            MonitorLastBeatAt = beatAt
        };
    }

    public async Task<GlobalSearchResultDto> SearchAsync(GlobalSearchDto search, CancellationToken cancellationToken = default)
    {
        var text = search.Text.Trim();
        if (text.Length < SearchMinLength)
        {
            return new GlobalSearchResultDto();
        }

        text = text[..Math.Min(text.Length, SearchMaxLength)];
        var limit = Math.Clamp(search.Limit, 1, 50);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var services = await serviceRepository.SearchAsync(
            new SearchServicesDto { Text = text, Access = search.Access, PageSize = limit }, cancellationToken);
        var keys = await remoteKeyRepository.SearchAsync(
            new SearchRemoteKeysDto { Text = text, Access = search.Access, Now = now, PageSize = limit }, cancellationToken);
        var consumers = (await consumerRepository.SearchAsync(search.Access, cancellationToken))
            .Where(x => Contains(x.Name, text) || Contains(x.OwnerName, text) || Contains(x.PrimaryEmail, text))
            .ToList();
        var incidents = await incidentRepository.SearchAsync(new SearchIncidentsDto
        {
            VisibleServiceIds = search.Access.AllServices ? null : await serviceRepository.GetVisibleIdsAsync(search.Access, cancellationToken),
            IncludeGlobal = true,
            Text = text,
            PageSize = limit
        }, cancellationToken);

        return new GlobalSearchResultDto
        {
            Services = services.Items,
            ServiceTotal = services.TotalCount,
            Keys = keys.Items,
            KeyTotal = keys.TotalCount,
            Consumers = consumers.Take(limit).ToList(),
            ConsumerTotal = consumers.Count,
            Incidents = incidents.Items,
            IncidentTotal = incidents.TotalCount
        };
    }

    private async Task<DashboardMailDto> GetMailAsync(List<Guid>? visibleServiceIds, CancellationToken cancellationToken)
    {
        var counts = await notificationJobRepository.CountByStateAsync(visibleServiceIds, cancellationToken);
        var recent = await notificationJobRepository.SearchAsync(
            new SearchNotificationJobsDto { VisibleServiceIds = visibleServiceIds, PageSize = ListLimit - 1 }, cancellationToken);
        var configuration = await smtpConfigurationRepository.GetAsync(cancellationToken);
        return new DashboardMailDto
        {
            SmtpConfigured = configuration?.IsConfigured == true,
            Queued = counts.GetValueOrDefault(NotificationJobState.Scheduled) + counts.GetValueOrDefault(NotificationJobState.Sending),
            Retrying = counts.GetValueOrDefault(NotificationJobState.Retrying),
            Failed = counts.GetValueOrDefault(NotificationJobState.Failed),
            DeadLetter = counts.GetValueOrDefault(NotificationJobState.DeadLetter),
            Recent = recent.Items
        };
    }

    private static bool HasMeasurement(MonitorCheckDto check) =>
        check.LastRunAt is not null && check.LastStatus is not (null or MonitorStatus.NotConfigured);

    private static bool Contains(string? value, string text) => value?.Contains(text, StringComparison.OrdinalIgnoreCase) == true;
}
