using System.Globalization;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Keys.Dtos;
using keymaster.Managers.Monitoring;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.ViewModels.Services;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Monitoring;

public static partial class MonitoringViewModelMapper
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    public static MonitoringOverviewQueryDto ToOverviewQueryDto(
        string? q, ServiceEnvironment? environment, MonitorStatus? status, int page, int pageSize, ServiceAccessDto access) => new()
    {
        Text = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
        Environment = environment,
        Status = status,
        Page = Math.Max(1, page),
        PageSize = pageSize,
        Access = access
    };

    public static IndexMonitoringViewModel ToIndexMonitoringViewModel(
        this MonitoringOverviewDto dto, MonitoringOverviewQueryDto query, bool hasAnyAccess, DisplayTimeZone timeZone)
    {
        int Count(params MonitorStatus[] statuses) => statuses.Sum(x => dto.Counts.GetValueOrDefault(x));
        var failed = Count(MonitorStatus.Offline, MonitorStatus.Unauthorized, MonitorStatus.NotFound, MonitorStatus.ProtocolError);
        var degraded = Count(MonitorStatus.Degraded);
        var unknown = Count(MonitorStatus.Unknown);
        var other = Count(MonitorStatus.NotConfigured, MonitorStatus.Paused);

        return new IndexMonitoringViewModel
        {
            Q = query.Text,
            Environment = query.Environment,
            Status = query.Status,
            EnvironmentOptions = [.. Enum.GetValues<ServiceEnvironment>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == query.Environment))],
            StatusOptions = [.. Enum.GetValues<MonitorStatus>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == query.Status))],
            Kpis =
            [
                new() { Label = "Online", Value = Count(MonitorStatus.Online).ToString(Danish), Detail = $"af {dto.ServiceCount} services", Icon = "check", Tone = "green" },
                new() { Label = "Forringet", Value = degraded.ToString(Danish), Detail = "Langsomme svar, 429 eller certifikat, der udløber", Icon = "clock", Tone = degraded > 0 ? "amber" : null },
                new() { Label = "Fejl", Value = failed.ToString(Danish), Detail = "Offline, afvist, findes ikke eller protokolfejl", Icon = "alert", Tone = failed > 0 ? "red" : null },
                new() { Label = "Ukendt", Value = unknown.ToString(Danish), Detail = dto.StaleCount > 0 ? $"{dto.StaleCount} med forældede målinger" : "Ingen frisk måling", Icon = "info", Tone = unknown > 0 ? "amber" : null },
                new() { Label = "Ikke overvåget", Value = other.ToString(Danish), Detail = "Kladder, pausede og uden adresser", Icon = "pause" }
            ],
            Items = [.. dto.Items.Select(x => new MonitoringListItemViewModel
            {
                ServiceId = x.ServiceId,
                Name = x.Name,
                EnvironmentText = x.Environment.GetDisplayName(),
                Group = x.Group,
                Overall = x.Interfaces.Overall.ToStatusViewModel(),
                KeyController = x.Interfaces.KeyController.ToStatusViewModel(),
                Rest = x.Interfaces.Rest.ToStatusViewModel(),
                Mcp = x.Interfaces.Mcp.ToStatusViewModel(),
                Tls = x.Interfaces.Tls.ToStatusViewModel(),
                Availability = ToAvailabilityViewModel(x.Hours, x.Availability24h, "de seneste 24 timer", TimeSpan.FromHours(1), timeZone)
            })],
            Page = dto.Page,
            PageSize = dto.PageSize,
            TotalCount = dto.TotalCount,
            ServiceCount = dto.ServiceCount,
            HasAnyAccess = hasAnyAccess,
            Worker = dto.Worker.ToWorkerBannerViewModel()
        };
    }

    public static ServiceMonitoringViewModel ToServiceMonitoringViewModel(
        this ServiceMonitoringDto dto, bool canOperate, DisplayTimeZone timeZone) => new()
    {
        Header = dto.Service.ToServiceHeaderViewModel(),
        Worker = dto.Worker.ToWorkerBannerViewModel(),
        KeyController = dto.Interfaces.KeyController.ToStatusViewModel(),
        Rest = dto.Interfaces.Rest.ToStatusViewModel(),
        Mcp = dto.Interfaces.Mcp.ToStatusViewModel(),
        Tls = dto.Interfaces.Tls.ToStatusViewModel(),
        CertificateNotAfter = dto.Interfaces.CertificateNotAfter,
        Availability = ToAvailabilityViewModel(dto.Hours, dto.Availability24h, "de seneste 24 timer", TimeSpan.FromHours(1), timeZone),
        Availability30dText = Percent(dto.Availability30d),
        AverageDurationText = dto.AverageDurationMs24h is { } ms ? $"{ms.ToString("N0", Danish)} ms" : "–",
        Checks = [.. dto.Checks.Select(ToCheckRowViewModel)],
        Results = [.. dto.RecentResults.Select(ToResultRowViewModel)],
        IsActive = dto.Service.Status == ServiceStatus.Active,
        CanOperate = canOperate
    };

    public static RestMonitoringViewModel ToRestMonitoringViewModel(
        this ServiceMonitoringDto dto, bool canOperate, bool isAdministrator, MonitorKeyDto? monitorKey, string? returnUrl) => new()
    {
        Header = dto.Service.ToServiceHeaderViewModel(),
        Worker = dto.Worker.ToWorkerBannerViewModel(),
        RestUrl = dto.Service.UrlFor(ServiceEndpointKind.Rest),
        OpenApiUrl = dto.Service.OpenApiUrl,
        Rest = dto.Interfaces.Rest.ToStatusViewModel(),
        Health = dto.Checks.First(x => x.Kind == MonitorCheckKind.RestHealth).ToCheckRowViewModel(),
        Synthetic = dto.Checks.First(x => x.Kind == MonitorCheckKind.RestSynthetic).ToCheckRowViewModel(),
        HasMonitorKey = dto.Service.CredentialFor(ServiceCredentialPurpose.Monitor) is not null,
        MonitorKeyRejected = dto.Checks.Any(x => x.Kind == MonitorCheckKind.RestSynthetic && x.Display.Status == MonitorStatus.Unauthorized),
        MonitorKey = dto.Service.ToMonitorKeyActionViewModel(monitorKey, isAdministrator, returnUrl),
        Results = [.. dto.RecentResults
            .Where(x => x.Kind is MonitorCheckKind.RestHealth or MonitorCheckKind.RestSynthetic)
            .Select(ToResultRowViewModel)],
        IsActive = dto.Service.Status == ServiceStatus.Active,
        CanOperate = canOperate,
        IsAdministrator = isAdministrator
    };

    public static SettingsMonitoringViewModel ToSettingsMonitoringViewModel(this ServiceMonitoringDto dto, MonitorCheckKind kind, CheckSettingsFormViewModel? form = null)
    {
        var check = dto.Checks.First(x => x.Kind == kind);
        return new SettingsMonitoringViewModel
        {
            Header = dto.Service.ToServiceHeaderViewModel(),
            Checks = [.. dto.Checks.Select(ToCheckRowViewModel)],
            Form = WithDisplay(form ?? check.ToCheckSettingsFormViewModel(), kind),
            HasMonitorKey = dto.Service.CredentialFor(ServiceCredentialPurpose.Monitor) is not null
        };
    }

    public static CheckSettingsFormViewModel ToCheckSettingsFormViewModel(this CheckStatusDto status)
    {
        var check = status.Check;
        var kind = status.Kind;
        return new CheckSettingsFormViewModel
        {
            Kind = kind,
            Enabled = check?.Enabled ?? true,
            IntervalSeconds = check?.IntervalSeconds ?? MonitorDefaults.IntervalSeconds(kind),
            TimeoutSeconds = check?.TimeoutSeconds ?? MonitorDefaults.TimeoutSeconds(kind),
            ExpectedStatus = check?.ExpectedStatus ?? MonitorDefaults.ExpectedStatus(kind),
            DegradedThresholdMs = check?.DegradedThresholdMs ?? MonitorDefaults.DegradedThresholdMs,
            Path = check?.Path
        };
    }

    private static CheckSettingsFormViewModel WithDisplay(CheckSettingsFormViewModel form, MonitorCheckKind kind)
    {
        form.Kind = kind;
        form.KindText = kind.GetDisplayName();
        form.KindDescription = kind.GetDisplayDescription();
        form.UsesExpectedStatus = MonitorDefaults.UsesExpectedStatus(kind);
        form.UsesThreshold = MonitorDefaults.UsesDegradedThreshold(kind);
        form.UsesPath = kind == MonitorCheckKind.RestSynthetic;
        form.MaxTimeoutSeconds = MonitorDefaults.MaxTimeoutSeconds(kind);
        return form;
    }

    public static MonitorCheckSettingsDto ToMonitorCheckSettingsDto(this CheckSettingsFormViewModel form) => new()
    {
        Enabled = form.Enabled,
        IntervalSeconds = form.IntervalSeconds ?? 0,
        TimeoutSeconds = form.TimeoutSeconds ?? 0,
        ExpectedStatus = form.ExpectedStatus,
        DegradedThresholdMs = form.DegradedThresholdMs ?? MonitorDefaults.DegradedThresholdMs,
        Path = form.Path
    };

    public static CheckRowViewModel ToCheckRowViewModel(this CheckStatusDto status)
    {
        var check = status.Check;
        return new CheckRowViewModel
        {
            Kind = status.Kind,
            KindText = status.Kind.GetDisplayName(),
            KindDescription = status.Kind.GetDisplayDescription(),
            Status = status.Display.ToStatusViewModel(),
            Exists = check is not null,
            Enabled = check?.Enabled ?? false,
            TargetUrl = status.TargetUrl,
            LastRunAt = check?.LastRunAt?.AsUtc(),
            NextRunAt = check?.NextRunAt.AsUtc(),
            LastSuccessAt = check?.LastSuccessAt?.AsUtc(),
            IntervalText = check is null ? "–" : Duration(check.IntervalSeconds),
            TimeoutText = check is null ? "–" : $"{check.TimeoutSeconds} sek.",
            ExpectedStatusText = check?.ExpectedStatus?.ToString(CultureInfo.InvariantCulture) ?? "–",
            ThresholdText = check is null || !MonitorDefaults.UsesDegradedThreshold(status.Kind) ? "–" : $"{check.DegradedThresholdMs.ToString("N0", Danish)} ms",
            LastDurationText = check?.LastDurationMs is { } ms ? $"{ms.ToString("N0", Danish)} ms" : "–",
            LastHttpStatusText = check?.LastHttpStatus?.ToString(CultureInfo.InvariantCulture),
            ConsecutiveFailures = check?.ConsecutiveFailures ?? 0,
            Path = check?.Path
        };
    }

    public static ResultRowViewModel ToResultRowViewModel(this MonitorResultDto dto) => new()
    {
        StartedAt = dto.StartedAt.AsUtc(),
        KindText = dto.Kind.GetDisplayName(),
        Status = new MonitorEvaluation(dto.Status, dto.Reason, dto.Message ?? string.Empty).ToStatusViewModel(),
        HttpStatusText = dto.HttpStatus?.ToString(CultureInfo.InvariantCulture) ?? "–",
        DurationText = $"{dto.DurationMs.ToString("N0", Danish)} ms",
        ProtocolVersion = dto.ProtocolVersion,
        Manual = dto.Manual
    };

    /// <summary>Beskeden efter Kør test nu. success er false, når en kontrol fejlede, eller når intet kunne køre.</summary>
    /// <summary>Kør MCP-test på fanen MCP sender scope "mcp", så kun MCP-kontrollerne køres.</summary>
    public const string McpRunScope = "mcp";

    public static IReadOnlyCollection<MonitorCheckKind>? ToRunKinds(string? scope) =>
        scope == McpRunScope ? MonitorDefaults.Kinds.Where(MonitorDefaults.IsMcp).ToList() : null;

    public static (bool Success, string Message) ToRunMessage(RunChecksResultDto result)
    {
        if (result.Result == RunChecksResult.NotActive)
        {
            return (false, "Servicen er ikke aktiv. Kun aktive services overvåges.");
        }

        if (result.Result == RunChecksResult.Busy)
        {
            return (false, "Kontrollerne kører allerede. Prøv igen om lidt.");
        }

        if (result.Runs.Count == 0)
        {
            return (false, "Ingen kontroller er slået til. Slå dem til under Kontrolindstillinger.");
        }

        var summary = string.Join(", ", result.Runs.Select(x => $"{x.Kind!.Value.GetDisplayName()}: {x.Evaluation!.Status.GetDisplayName()}"));
        var busy = result.BusyCount > 0 ? $" {result.BusyCount} kørte allerede og blev sprunget over." : string.Empty;
        return result.Runs.Any(x => x.Evaluation!.IsDown)
            ? (false, $"Testen er kørt, og mindst én kontrol fejlede. {summary}.{busy}")
            : (true, $"Testen er kørt. {summary}.{busy}");
    }

    public static WorkerBannerViewModel ToWorkerBannerViewModel(this WorkerStatusDto dto) => new()
    {
        IsAlive = dto.IsAlive,
        RunsHere = dto.RunsHere,
        LastBeatAt = dto.LastBeatAt
    };

    /// <summary>Status som chip. Teksten bærer betydningen, farven og ikonet er ekstra.</summary>
    public static MonitorStatusViewModel ToStatusViewModel(this MonitorEvaluation evaluation)
    {
        var (tone, icon) = Look(evaluation.Status);
        return new MonitorStatusViewModel
        {
            Text = evaluation.Status.GetDisplayName(),
            Tone = tone,
            Icon = icon,
            Description = evaluation.Status.GetDisplayDescription(),
            Message = evaluation.Message,
            ReasonText = evaluation.Reason == MonitorReason.None ? null : evaluation.Reason.GetDisplayName()
        };
    }

    public static (string Tone, string Icon) Look(MonitorStatus status) => status switch
    {
        MonitorStatus.Online => ("green", "check"),
        MonitorStatus.Degraded => ("amber", "clock"),
        MonitorStatus.Offline or MonitorStatus.Unauthorized or MonitorStatus.NotFound or MonitorStatus.ProtocolError => ("red", "x"),
        MonitorStatus.Paused => ("gray", "pause"),
        MonitorStatus.NotConfigured => ("gray", "dots"),
        _ => ("gray", "info")
    };

    public static AvailabilityViewModel ToAvailabilityViewModel(
        List<AvailabilityBarDto> bars, double? percent, string period, TimeSpan step, DisplayTimeZone timeZone) => new()
    {
        Bars = [.. bars.Select(bar => new AvailabilityBarViewModel
        {
            CssClass = bar.Percent switch
            {
                null => "tick unknown",
                >= 99.9 => "tick",
                >= 95 => "tick warn",
                _ => "tick bad"
            },
            Title = $"{timeZone.Format(bar.Start, DisplayTimeZone.TimeFormat)}–{timeZone.Format(bar.Start + step, DisplayTimeZone.TimeFormat)}: " +
                    (bar.Total == 0 ? "ingen målinger" : $"{Percent(bar.Percent)} ({bar.Total} målinger)")
        })],
        PercentText = Percent(percent),
        Label = percent is null ? $"Tilgængelighed {period}: ingen målinger" : $"Tilgængelighed {period}: {Percent(percent)}"
    };

    public static string Percent(double? value) =>
        value is null ? "–" : (Math.Floor(value.Value * 10) / 10).ToString("0.0", Danish) + " %";

    /// <summary>Et interval i sekunder som tekst, fx "1 minut", "5 minutter" eller "1 døgn".</summary>
    public static string Duration(int seconds) => seconds switch
    {
        _ when seconds % 86400 == 0 => seconds == 86400 ? "1 døgn" : $"{seconds / 86400} døgn",
        _ when seconds % 3600 == 0 => seconds == 3600 ? "1 time" : $"{seconds / 3600} timer",
        _ when seconds % 60 == 0 => seconds == 60 ? "1 minut" : $"{seconds / 60} minutter",
        _ => $"{seconds} sekunder"
    };

    private static FilterOptionViewModel Option(string value, string text, bool selected) => new() { Value = value, Text = text, Selected = selected };
}
