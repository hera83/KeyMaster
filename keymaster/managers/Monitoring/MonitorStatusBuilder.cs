using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Monitoring;

/// <summary>
/// Bygger status pr. kontrol og grænseflade og tilgængeligheden ud fra kontrollerne og aggregaterne. Rene funktioner, som
/// både overvågningen og dashboardet bruger, så de altid viser det samme (managers må ikke kalde hinanden).
/// </summary>
public static class MonitorStatusBuilder
{
    /// <summary>
    /// De kontroller, der tæller med i tilgængeligheden. TLS kører kun én gang i døgnet, og MCP-kataloget og tool-testen
    /// måler indhold frem for tilgængelighed, så de tæller ikke.
    /// </summary>
    public static readonly MonitorCheckKind[] AvailabilityKinds =
        [MonitorCheckKind.KeyController, MonitorCheckKind.RestHealth, MonitorCheckKind.RestSynthetic, MonitorCheckKind.McpProtocol];

    public static List<CheckStatusDto> CheckStatuses(ServiceDto service, List<MonitorCheckDto> checks, int toolTests, DateTime now)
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

    public static InterfaceStatusDto Interfaces(ServiceDto service, List<MonitorCheckDto> checks, int toolTests, DateTime now)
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

    /// <summary>Tilgængeligheden pr. time eller døgn fra <paramref name="first"/>: kontrollerne i <see cref="AvailabilityKinds"/> lagt sammen.</summary>
    public static List<AvailabilityBarDto> Bars(IEnumerable<MonitorAggregateDto> aggregates, DateTime first, int count, TimeSpan step)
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

    /// <summary>Andelen oppe af de målinger, der gav et svar. null uden målinger.</summary>
    public static double? Availability(List<AvailabilityBarDto> bars)
    {
        var up = bars.Sum(x => x.Up);
        var failed = bars.Sum(x => x.Failed);
        return up + failed == 0 ? null : 100.0 * up / (up + failed);
    }

    public static DateTime HourStart(DateTime value) => new(value.Year, value.Month, value.Day, value.Hour, 0, 0, DateTimeKind.Utc);

    public static DateTime DayStart(DateTime value) => new(value.Year, value.Month, value.Day, 0, 0, 0, DateTimeKind.Utc);
}
