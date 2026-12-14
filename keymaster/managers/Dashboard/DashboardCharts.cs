using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Dashboard.Dtos;
using keymaster.Managers.Monitoring;
using keymaster.Repositories.MonitorChecks.Dtos;

namespace keymaster.Managers.Dashboard;

/// <summary>
/// Dashboardets grafer: tilgængelighed og svartid pr. grænseflade, beregnet ud fra aggregaterne. Rene funktioner.
/// Tid uden målinger og målinger uden et brugbart svar (Ukendt) tæller ikke med i tilgængeligheden, og ikke-konfigurerede
/// endpoints har ingen målinger. Svartiden er gennemsnittet af de vellykkede målinger, og timeouts tælles for sig.
/// </summary>
public static class DashboardCharts
{
    /// <summary>Kontrollerne bag hver grænseflade. Samme kontroller som tilgængeligheden i overvågningen.</summary>
    public static readonly IReadOnlyDictionary<DashboardInterface, MonitorCheckKind[]> Kinds = new Dictionary<DashboardInterface, MonitorCheckKind[]>
    {
        [DashboardInterface.KeyController] = [MonitorCheckKind.KeyController],
        [DashboardInterface.Rest] = [MonitorCheckKind.RestHealth, MonitorCheckKind.RestSynthetic],
        [DashboardInterface.Mcp] = [MonitorCheckKind.McpProtocol]
    };

    /// <summary>Den aggregering, perioden bygger på.</summary>
    public static MonitorPeriod SourcePeriod(DashboardPeriod period) => period == DashboardPeriod.Month ? MonitorPeriod.Day : MonitorPeriod.Hour;

    /// <summary>Første periode, længden af én periode og antallet af perioder, så den sidste indeholder <paramref name="now"/>.</summary>
    public static (DateTime First, TimeSpan Step, int Count) Buckets(DashboardPeriod period, DateTime now)
    {
        var hour = MonitorStatusBuilder.HourStart(now);
        return period switch
        {
            DashboardPeriod.Week => (hour.AddHours(-(hour.Hour % 6)).AddHours(-6 * 27), TimeSpan.FromHours(6), 28),
            DashboardPeriod.Month => (MonitorStatusBuilder.DayStart(now).AddDays(-29), TimeSpan.FromDays(1), 30),
            _ => (hour.AddHours(-23), TimeSpan.FromHours(1), 24)
        };
    }

    public static DashboardChartDto Build(DashboardPeriod period, DateTime now, IEnumerable<MonitorAggregateDto> aggregates)
    {
        var (first, step, count) = Buckets(period, now);
        var rows = aggregates.ToList();
        var series = Kinds.Select(pair =>
        {
            var points = Enumerable.Range(0, count).Select(i => new DashboardPointDto { Start = first + step * i }).ToList();
            foreach (var row in rows.Where(x => pair.Value.Contains(x.Kind)))
            {
                var index = (int)Math.Floor((row.PeriodStart.AsUtc() - first) / step);
                if (index < 0 || index >= count)
                {
                    continue;
                }

                var point = points[index];
                point.Up += row.Online + row.Degraded;
                point.Failed += row.Failed;
                point.Unknown += row.Unknown;
                point.Timeouts += row.Timeouts;
                point.SuccessDurationMsSum += row.SuccessDurationMsSum;
            }

            var covered = points.Count(x => x.HasMeasurements);
            return new DashboardSeriesDto
            {
                Interface = pair.Key,
                Points = points,
                Availability = Availability(points),
                AverageDurationMs = AverageDuration(points),
                Timeouts = points.Sum(x => x.Timeouts),
                CoveredBuckets = covered,
                Coverage = (double)covered / count
            };
        }).ToList();

        var all = series.SelectMany(x => x.Points).ToList();
        var coveredAny = Enumerable.Range(0, count).Count(i => series.Any(x => x.Points[i].HasMeasurements));
        return new DashboardChartDto
        {
            Period = period,
            First = first,
            Step = step,
            BucketCount = count,
            Series = series,
            Availability = Availability(all),
            AverageDurationMs = AverageDuration(all),
            Timeouts = all.Sum(x => x.Timeouts),
            CoveredBuckets = coveredAny,
            Coverage = (double)coveredAny / count
        };
    }

    private static double? Availability(List<DashboardPointDto> points)
    {
        var up = points.Sum(x => x.Up);
        var failed = points.Sum(x => x.Failed);
        return up + failed == 0 ? null : 100.0 * up / (up + failed);
    }

    private static double? AverageDuration(List<DashboardPointDto> points)
    {
        var up = points.Sum(x => x.Up);
        return up == 0 ? null : (double)points.Sum(x => x.SuccessDurationMsSum) / up;
    }
}
