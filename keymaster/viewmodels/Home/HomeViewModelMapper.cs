using System.Globalization;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Dashboard;
using keymaster.Managers.Dashboard.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.ViewModels.Alarms;
using keymaster.ViewModels.ApiKeys;
using keymaster.ViewModels.Monitoring;
using keymaster.ViewModels.Notifications;

namespace keymaster.ViewModels.Home;

public static class HomeViewModelMapper
{
    public const string DefaultPeriod = "24h";

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    private static readonly (string Value, DashboardPeriod Period)[] Periods =
        [("24h", DashboardPeriod.Day), ("7d", DashboardPeriod.Week), ("30d", DashboardPeriod.Month)];

    /// <summary>Farverne følger grænsefladen (aldrig rækkefølgen), og de er valideret for begge temaer i site.css.</summary>
    private static readonly Dictionary<DashboardInterface, string> SeriesClasses = new()
    {
        [DashboardInterface.KeyController] = "series-1",
        [DashboardInterface.Rest] = "series-2",
        [DashboardInterface.Mcp] = "series-3"
    };

    /// <summary>Kandidaterne til y-aksens bund i grafen over tilgængelighed: den højeste, der stadig viser alle værdier.</summary>
    private static readonly double[] AvailabilityFloors = [99, 98, 95, 90, 80, 50, 0];

    public static string NormalizePeriod(string? period) => Periods.Any(x => x.Value == period) ? period! : DefaultPeriod;

    /// <summary>Udløbsvinduet fra filteret, ellers standarden fra Administration → Generelt.</summary>
    public static int NormalizeWindow(int? window, int defaultWindow) =>
        ApiKeysViewModelMapper.NormalizeExpiresWithin(window) ?? ApiKeysViewModelMapper.NormalizeExpiresWithin(defaultWindow) ?? DashboardManager.DefaultExpiryWindowDays;

    public static DashboardQueryDto ToDashboardQueryDto(
        ServiceAccessDto access, ServiceEnvironment? environment, string? group, int window, string period, bool includeMail) => new()
    {
        Access = access,
        Environment = environment,
        Group = string.IsNullOrWhiteSpace(group) ? null : group.Trim(),
        ExpiryWindowDays = window,
        Period = Periods.First(x => x.Value == period).Period,
        IncludeMail = includeMail
    };

    public static IndexHomeViewModel ToIndexHomeViewModel(
        this DashboardDto dto, DashboardQueryDto query, string period, bool canRegister, DisplayTimeZone timeZone) => new()
    {
        Environment = query.Environment,
        Group = query.Group,
        Window = query.ExpiryWindowDays,
        Period = period,
        EnvironmentOptions = [.. Enum.GetValues<ServiceEnvironment>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == query.Environment))],
        GroupOptions = [.. dto.Groups.Select(x => Option(x, x, string.Equals(x, query.Group, StringComparison.OrdinalIgnoreCase)))],
        WindowOptions = [.. ApiKeysViewModelMapper.ExpiresWithinChoices.Select(x =>
            Option(x.ToString(CultureInfo.InvariantCulture), $"{x} dage", x == query.ExpiryWindowDays))],
        PeriodOptions = [.. Periods.Select(x => Option(x.Value, x.Period.GetDisplayName(), x.Value == period))],
        HasFilter = query.Environment is not null || query.Group is not null,
        CanRegister = canRegister,
        Dashboard = dto.ToDashboardHomeViewModel(query, timeZone)
    };

    public static DashboardHomeViewModel ToDashboardHomeViewModel(this DashboardDto dto, DashboardQueryDto query, DisplayTimeZone timeZone)
    {
        var chart = dto.Chart;
        var unit = BucketUnit(chart.Period);
        var periodText = chart.Period.GetDisplayName();
        var labels = PeriodLabels(chart, timeZone);
        var xTicks = XTicks(chart, timeZone);

        return new DashboardHomeViewModel
        {
            GeneratedAt = dto.GeneratedAt,
            GeneratedText = timeZone.Format(dto.GeneratedAt, "HH:mm:ss"),
            Environment = query.Environment,
            Group = query.Group,
            HasFilter = query.Environment is not null || query.Group is not null,
            HasAnyAccess = query.Access.AllServices || query.Access.Environments.Count > 0 || query.Access.ServiceIds.Count > 0,
            ServiceCount = dto.ServiceCount,
            ServiceDetail = ServiceDetail(dto),
            ServiceTone = dto.FailingServiceCount > 0 ? "red" : dto.StaleServiceCount + dto.KeysStaleServiceCount > 0 ? "amber" : string.Empty,
            ActiveKeyCount = dto.ActiveKeyCount,
            ActiveIncidentCount = dto.ActiveIncidentCount,
            IncidentDetail = dto.ActiveIncidentCount == 0
                ? "Ingen åbne hændelser"
                : dto.UnacknowledgedIncidentCount == 0 ? "Alle er kvitteret" : $"{dto.UnacknowledgedIncidentCount} ikke kvitteret",
            IncidentTone = dto.UnacknowledgedIncidentCount > 0 ? "red" : dto.ActiveIncidentCount > 0 ? "amber" : string.Empty,
            ExpiringKeyCount = dto.ExpiringKeyCount,
            ExpiryWindowDays = dto.ExpiryWindowDays,
            ExpiryTone = dto.ExpiringKeyCount > 0 ? "amber" : string.Empty,
            MonitorDown = !dto.MonitorAlive,
            MonitorLastBeatAt = dto.MonitorLastBeatAt,
            PeriodText = periodText,
            AvailabilityText = Percent(chart.Availability),
            AvailabilityDetail = Coverage(chart.CoveredBuckets, chart.BucketCount, chart.Coverage, unit),
            AvailabilityChart = new LineChart
            {
                Title = $"Tilgængelighed pr. grænseflade, {periodText}",
                Summary = $"Tilgængelighed {periodText}: " +
                          string.Join(", ", chart.Series.Select(x => $"{x.Interface.GetDisplayName()} {Percent(x.Availability, "ingen målinger")}")) +
                          $". {Coverage(chart.CoveredBuckets, chart.BucketCount, chart.Coverage, unit)}.",
                YMin = AvailabilityFloors.First(floor => chart.Series.SelectMany(x => x.Points).All(p => p.Availability is not { } v || v >= floor)),
                YMax = 100,
                XTicks = xTicks,
                PeriodLabels = labels,
                Series = [.. chart.Series.Select(series => new LineChartSeries
                {
                    Name = series.Interface.GetDisplayName(),
                    CssClass = SeriesClasses[series.Interface],
                    Values = [.. series.Points.Select(x => x.Availability)],
                    ValueLabels = [.. series.Points.Select(x => x.HasMeasurements
                        ? $"{Percent(x.Availability)} ({x.Up + x.Failed} målinger)"
                        : "ingen målinger")],
                    Total = Percent(series.Availability, "ingen målinger")
                })]
            }.WithAvailabilityTicks(),
            DurationText = Duration(chart.AverageDurationMs),
            DurationDetail = (chart.Timeouts == 0 ? "Ingen timeouts" : chart.Timeouts == 1 ? "1 timeout" : $"{chart.Timeouts} timeouts") +
                             " · kun vellykkede målinger",
            DurationChart = DurationChart(chart, periodText, xTicks, labels),
            NoMeasurements = chart.CoveredBuckets == 0,
            Services = [.. dto.Services.Select(ToRow)],
            Incidents = [.. dto.RecentIncidents.Select(x => new DashboardIncidentViewModel
            {
                Id = x.Id,
                Title = x.Title,
                Detail = string.Join(" · ", new[] { AlarmsViewModelMapper.NumberText(x.Number), x.ServiceName ?? "KeyMaster", x.EventType.GetDisplayName() }),
                PriorityText = x.Priority.GetDisplayName(),
                PriorityTone = AlarmsViewModelMapper.PriorityTone(x.Priority),
                StatusText = x.Status.GetDisplayName(),
                OpenedAt = x.OpenedAt.AsUtc()
            })],
            Expiries = [.. dto.UpcomingExpiries.Where(x => x.ExpiresAt is not null).Select(x =>
            {
                var left = x.ExpiresAt!.Value.AsUtc() - dto.GeneratedAt;
                return new DashboardExpiryViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    Detail = string.Join(" · ", new[] { x.ServiceName, x.ConsumerName ?? (x.IsSystemKey ? "Systemnøgle" : "Ingen forbruger") }),
                    ExpiresAt = x.ExpiresAt.Value.AsUtc(),
                    DaysText = left.TotalDays < 1 ? "inden for et døgn" : left.TotalDays < 2 ? "om 1 dag" : $"om {(int)left.TotalDays} dage",
                    Tone = left.TotalDays <= 7 ? "red" : left.TotalDays <= ApiKeysViewModelMapper.ExpiresSoonDays ? "amber" : "blue"
                };
            })],
            Mail = dto.Mail is null ? null : new DashboardMailViewModel
            {
                SmtpConfigured = dto.Mail.SmtpConfigured,
                Queued = dto.Mail.Queued,
                Retrying = dto.Mail.Retrying,
                Failed = dto.Mail.Failed,
                DeadLetter = dto.Mail.DeadLetter,
                Recent = [.. dto.Mail.Recent.Select(x => new DashboardMailItemViewModel
                {
                    Id = x.Id,
                    Subject = x.Subject,
                    Recipient = x.Recipient,
                    StateText = x.State.GetDisplayName(),
                    StateTone = NotificationsViewModelMapper.StateTone(x.State),
                    At = (x.SentAt ?? x.UpdatedAt).AsUtc()
                })]
            }
        };
    }

    /// <summary>Procent med to decimaler, rundet ned, så 99,999 % ikke vises som 100 %.</summary>
    public static string Percent(double? value, string empty = "–") =>
        value is null ? empty : (Math.Floor(value.Value * 100) / 100).ToString("0.##", Danish) + " %";

    public static string Duration(double? milliseconds) =>
        milliseconds is null ? "–" : Math.Round(milliseconds.Value).ToString("N0", Danish) + " ms";

    private static DashboardServiceRowViewModel ToRow(DashboardServiceDto x) => new()
    {
        Id = x.Id,
        Name = x.Name,
        Description = x.Description,
        EnvironmentText = x.Environment.GetDisplayName(),
        StatusText = x.Status == ServiceStatus.Active ? null : x.Status.GetDisplayName(),
        KeyController = x.Interfaces.KeyController.ToStatusViewModel(),
        Rest = x.Interfaces.Rest.ToStatusViewModel(),
        Mcp = x.Interfaces.Mcp.ToStatusViewModel(),
        LastCheckedAt = x.LastCheckedAt,
        DurationText = x.RestDurationMs is { } ms ? Duration(ms) : "–",
        ActiveKeys = x.ActiveKeys,
        MonitoringStale = x.MonitoringStale,
        KeysStale = x.KeysStale
    };

    private static string ServiceDetail(DashboardDto dto)
    {
        List<string> parts = [];
        if (dto.FailingServiceCount > 0)
        {
            parts.Add($"{dto.FailingServiceCount} med fejl");
        }
        if (dto.StaleServiceCount > 0)
        {
            parts.Add($"{dto.StaleServiceCount} med forældede målinger");
        }
        if (dto.KeysStaleServiceCount > 0)
        {
            parts.Add($"{dto.KeysStaleServiceCount} med forældede nøgler");
        }

        return parts.Count == 0 ? (dto.ServiceCount == 0 ? "Ingen services" : "Ingen fejl") : string.Join(" · ", parts);
    }

    private static LineChart WithAvailabilityTicks(this LineChart chart)
    {
        var step = (chart.YMax - chart.YMin) / 4;
        chart.YTicks = [.. Enumerable.Range(0, 5).Select(i => chart.YMin + step * i).Select(v => (v, v.ToString("0.##", Danish) + " %"))];
        return chart;
    }

    private static LineChart DurationChart(DashboardChartDto chart, string periodText, List<(int, string)> xTicks, List<string> labels)
    {
        var max = chart.Series.SelectMany(x => x.Points).Select(x => x.AverageDurationMs ?? 0).DefaultIfEmpty(0).Max();
        var top = NiceCeiling(Math.Max(max, 10));
        return new LineChart
        {
            Title = $"Gennemsnitlig svartid pr. grænseflade, {periodText}",
            Summary = $"Gennemsnitlig svartid for vellykkede målinger {periodText}: " +
                      string.Join(", ", chart.Series.Select(x => $"{x.Interface.GetDisplayName()} {(x.AverageDurationMs is null ? "ingen målinger" : Duration(x.AverageDurationMs))}")) +
                      $". Timeouts: {chart.Timeouts}.",
            YMin = 0,
            YMax = top,
            YTicks = [.. Enumerable.Range(0, 5).Select(i => top / 4 * i).Select(v => (v, Math.Round(v).ToString("N0", Danish) + " ms"))],
            XTicks = xTicks,
            PeriodLabels = labels,
            Series = [.. chart.Series.Select(series => new LineChartSeries
            {
                Name = series.Interface.GetDisplayName(),
                CssClass = SeriesClasses[series.Interface],
                Values = [.. series.Points.Select(x => x.AverageDurationMs)],
                ValueLabels = [.. series.Points.Select(x =>
                    (x.AverageDurationMs is null ? (x.HasMeasurements ? "ingen vellykkede målinger" : "ingen målinger") : Duration(x.AverageDurationMs)) +
                    (x.Timeouts == 0 ? string.Empty : x.Timeouts == 1 ? ", 1 timeout" : $", {x.Timeouts} timeouts"))],
                Total = series.AverageDurationMs is null ? "ingen målinger" : Duration(series.AverageDurationMs)
            })]
        };
    }

    /// <summary>Et pænt loft til y-aksen: 1, 2, 2,5 eller 5 gange en tierpotens.</summary>
    private static double NiceCeiling(double value)
    {
        var power = Math.Pow(10, Math.Floor(Math.Log10(value)));
        foreach (var factor in new[] { 1, 2, 2.5, 5, 10 })
        {
            if (factor * power >= value)
            {
                return factor * power;
            }
        }

        return 10 * power;
    }

    private static string Coverage(int covered, int count, double coverage, string unit) =>
        $"Dækning {Math.Round(coverage * 100).ToString("0", Danish)} %: målinger i {covered} af {count} {unit}";

    private static string BucketUnit(DashboardPeriod period) => period switch
    {
        DashboardPeriod.Week => "perioder á 6 timer",
        DashboardPeriod.Month => "døgn",
        _ => "timer"
    };

    private static List<string> PeriodLabels(DashboardChartDto chart, DisplayTimeZone timeZone) =>
        [.. Enumerable.Range(0, chart.BucketCount).Select(i =>
        {
            var start = chart.First + chart.Step * i;
            return chart.Period switch
            {
                DashboardPeriod.Month => timeZone.Format(start, DisplayTimeZone.DateFormat),
                _ => $"{timeZone.Format(start, "dd.MM HH:mm")}–{timeZone.Format(start + chart.Step, DisplayTimeZone.TimeFormat)}"
            };
        })];

    private static List<(int, string)> XTicks(DashboardChartDto chart, DisplayTimeZone timeZone) =>
        [.. Enumerable.Range(0, chart.BucketCount).Select(i =>
        {
            var start = chart.First + chart.Step * i;
            var local = timeZone.ToLocal(start);
            return chart.Period switch
            {
                DashboardPeriod.Week => local.Hour < 6 ? (i, timeZone.Format(start, "dd.MM")) : (-1, string.Empty),
                DashboardPeriod.Month => (chart.BucketCount - 1 - i) % 5 == 0 ? (i, timeZone.Format(start, "dd.MM")) : (-1, string.Empty),
                _ => local.Hour % 6 == 0 ? (i, timeZone.Format(start, DisplayTimeZone.TimeFormat)) : (-1, string.Empty)
            };
        }).Where(x => x.Item1 >= 0)];

    private static OptionViewModel Option(string value, string text, bool selected) => new() { Value = value, Text = text, Selected = selected };
}
