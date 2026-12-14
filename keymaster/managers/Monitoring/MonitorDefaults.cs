using keymaster.Data.Models;
using keymaster.Repositories.MonitorChecks.Dtos;

namespace keymaster.Managers.Monitoring;

/// <summary>Standardindstillinger og grænser for hver slags kontrol.</summary>
public static class MonitorDefaults
{
    public const int MinIntervalSeconds = 30;
    public const int MaxIntervalSeconds = 604800;
    public const int MinTimeoutSeconds = 1;

    /// <summary>KeyController bruger klienten OutboundClients.KeyController (30 s), de andre OutboundClients.Monitor (15 s).</summary>
    public const int MaxKeyControllerTimeoutSeconds = 30;
    public const int MaxMonitorTimeoutSeconds = 15;

    public const int MinExpectedStatus = 100;
    public const int MaxExpectedStatus = 599;
    public const int MinDegradedThresholdMs = 100;
    public const int MaxDegradedThresholdMs = 60000;

    /// <summary>Alle slags kontroller. Hver service har én af hver.</summary>
    public static readonly IReadOnlyList<MonitorCheckKind> Kinds = Enum.GetValues<MonitorCheckKind>();

    public static int IntervalSeconds(MonitorCheckKind kind) => kind switch
    {
        MonitorCheckKind.KeyController => 300,
        MonitorCheckKind.RestHealth => 60,
        MonitorCheckKind.RestSynthetic => 300,
        MonitorCheckKind.Tls => 86400,
        MonitorCheckKind.McpProtocol => 60,
        MonitorCheckKind.McpDiscovery => 300,
        MonitorCheckKind.McpToolTest => 900,
        _ => 300
    };

    public static int TimeoutSeconds(MonitorCheckKind kind) => kind switch
    {
        MonitorCheckKind.KeyController => 30,
        MonitorCheckKind.McpDiscovery or MonitorCheckKind.McpToolTest => 15,
        _ => 10
    };

    /// <summary>MCP-kontrollerne: protokol, katalog og tool-test.</summary>
    public static bool IsMcp(MonitorCheckKind kind) =>
        kind is MonitorCheckKind.McpProtocol or MonitorCheckKind.McpDiscovery or MonitorCheckKind.McpToolTest;

    /// <summary>Den grænseflade i registeret, kontrollen måler (og som giver dens start-timeout). TLS har ingen.</summary>
    public static ServiceEndpointKind? EndpointKind(MonitorCheckKind kind) => kind switch
    {
        MonitorCheckKind.KeyController => ServiceEndpointKind.KeyController,
        MonitorCheckKind.RestHealth or MonitorCheckKind.RestSynthetic => ServiceEndpointKind.Rest,
        _ when IsMcp(kind) => ServiceEndpointKind.Mcp,
        _ => null
    };

    public static int MaxTimeoutSeconds(MonitorCheckKind kind) =>
        kind == MonitorCheckKind.KeyController ? MaxKeyControllerTimeoutSeconds : MaxMonitorTimeoutSeconds;

    /// <summary>Den forventede statuskode. Kun REST-kontrollerne har en.</summary>
    public static int? ExpectedStatus(MonitorCheckKind kind) => UsesExpectedStatus(kind) ? 200 : null;

    public static bool UsesExpectedStatus(MonitorCheckKind kind) => kind is MonitorCheckKind.RestHealth or MonitorCheckKind.RestSynthetic;

    /// <summary>Grænsen for et langsomt svar. TLS bruger den ikke (Forringet, når certifikatet udløber snart).</summary>
    public static bool UsesDegradedThreshold(MonitorCheckKind kind) => kind != MonitorCheckKind.Tls;

    public const int DegradedThresholdMs = 2000;

    /// <summary>Kataloget kræver flere kald (alle sider af tools, prompts og resources) og får en højere grænse.</summary>
    public const int McpDiscoveryDegradedThresholdMs = 5000;

    public static int DefaultDegradedThresholdMs(MonitorCheckKind kind) =>
        kind == MonitorCheckKind.McpDiscovery ? McpDiscoveryDegradedThresholdMs : DegradedThresholdMs;

    /// <summary>
    /// En ny kontrol med standardindstillinger og intervallet fra systemindstillingerne (Administration → Generelt). Endpointets
    /// timeout og forventede status bruges, når de er sat i registeret. Timeout er altid kortere end intervallet.
    /// </summary>
    public static NewMonitorCheckDto Create(Guid serviceId, MonitorCheckKind kind, int intervalSeconds, DateTime nextRunAt, int? endpointTimeoutSeconds, int? endpointExpectedStatus) => new()
    {
        ServiceId = serviceId,
        Kind = kind,
        IntervalSeconds = Math.Clamp(intervalSeconds, MinIntervalSeconds, MaxIntervalSeconds),
        TimeoutSeconds = Math.Min(endpointTimeoutSeconds is { } timeout
            ? Math.Clamp(timeout, MinTimeoutSeconds, MaxTimeoutSeconds(kind))
            : TimeoutSeconds(kind), Math.Max(MinTimeoutSeconds, intervalSeconds - 1)),
        ExpectedStatus = UsesExpectedStatus(kind)
            ? endpointExpectedStatus is >= MinExpectedStatus and <= MaxExpectedStatus ? endpointExpectedStatus : ExpectedStatus(kind)
            : null,
        DegradedThresholdMs = DefaultDegradedThresholdMs(kind),
        NextRunAt = nextRunAt
    };

    /// <summary>Kontrollerer Kontrolindstillinger. Tom liste, når de er gyldige. Teksterne vises i formularen.</summary>
    public static List<(string Field, string Message)> Validate(MonitorCheckKind kind, MonitorCheckSettingsDto settings)
    {
        List<(string, string)> errors = [];
        if (settings.IntervalSeconds is < MinIntervalSeconds or > MaxIntervalSeconds)
        {
            errors.Add((nameof(settings.IntervalSeconds), $"Intervallet skal være mellem {MinIntervalSeconds} og {MaxIntervalSeconds} sekunder."));
        }

        var maxTimeout = MaxTimeoutSeconds(kind);
        if (settings.TimeoutSeconds < MinTimeoutSeconds || settings.TimeoutSeconds > maxTimeout)
        {
            errors.Add((nameof(settings.TimeoutSeconds), $"Timeout skal være mellem {MinTimeoutSeconds} og {maxTimeout} sekunder."));
        }
        else if (settings.TimeoutSeconds >= settings.IntervalSeconds)
        {
            errors.Add((nameof(settings.TimeoutSeconds), "Timeout skal være kortere end intervallet."));
        }

        if (UsesExpectedStatus(kind) && settings.ExpectedStatus is not (>= MinExpectedStatus and <= MaxExpectedStatus))
        {
            errors.Add((nameof(settings.ExpectedStatus), $"Forventet status skal være en HTTP-statuskode mellem {MinExpectedStatus} og {MaxExpectedStatus}."));
        }

        if (UsesDegradedThreshold(kind) && settings.DegradedThresholdMs is < MinDegradedThresholdMs or > MaxDegradedThresholdMs)
        {
            errors.Add((nameof(settings.DegradedThresholdMs), $"Grænsen for langsomt svar skal være mellem {MinDegradedThresholdMs} og {MaxDegradedThresholdMs} ms."));
        }

        if (kind == MonitorCheckKind.RestSynthetic && MonitorTargets.ValidatePath(settings.Path) is { } pathError)
        {
            errors.Add((nameof(settings.Path), pathError));
        }

        return errors;
    }
}
