using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Services.HttpMonitor;
using keymaster.Services.HttpMonitor.Dtos.Probes;
using keymaster.Services.KeyController;
using keymaster.Services.McpMonitor;
using keymaster.Services.McpMonitor.Dtos.Results;

namespace keymaster.Managers.Monitoring;

/// <summary>Statusreglerne: oversætter målinger til en status og beregner den status, siderne viser. Rene funktioner.</summary>
public static class MonitorRules
{
    /// <summary>HTTP-svar på REST health og REST-testen.</summary>
    public static MonitorEvaluation EvaluateHttp(HttpProbeResultDto result, int expectedStatus, int degradedThresholdMs)
    {
        var ms = (long)result.Duration.TotalMilliseconds;
        return result.Outcome switch
        {
            HttpProbeOutcome.Responded when result.StatusCode == expectedStatus => ms > degradedThresholdMs
                ? new(MonitorStatus.Degraded, MonitorReason.Slow, $"HTTP {result.StatusCode} på {ms} ms, langsommere end grænsen på {degradedThresholdMs} ms.")
                : new(MonitorStatus.Online, MonitorReason.None, $"HTTP {result.StatusCode} på {ms} ms."),
            HttpProbeOutcome.Responded => EvaluateStatusCode(result.StatusCode ?? 0, expectedStatus),
            HttpProbeOutcome.Redirect => new(MonitorStatus.ProtocolError, MonitorReason.Redirect,
                $"Servicen svarede med en omdirigering ({result.StatusCode}), som KeyMaster ikke følger. Brug den endelige adresse."),
            HttpProbeOutcome.Timeout => new(MonitorStatus.Offline, MonitorReason.Timeout, result.Message),
            HttpProbeOutcome.DnsFailure => new(MonitorStatus.Offline, MonitorReason.DnsFailure, result.Message),
            HttpProbeOutcome.ConnectionFailed => new(MonitorStatus.Offline, MonitorReason.ConnectionFailed, result.Message),
            HttpProbeOutcome.TlsFailure => new(MonitorStatus.Offline, MonitorReason.TlsFailure, result.Message),
            HttpProbeOutcome.Blocked => new(MonitorStatus.Unknown, MonitorReason.Blocked, result.Message),
            _ => new(MonitorStatus.Unknown, MonitorReason.CheckFailed, result.Message)
        };
    }

    private static MonitorEvaluation EvaluateStatusCode(int statusCode, int expectedStatus) => statusCode switch
    {
        401 or 403 => new(MonitorStatus.Unauthorized, MonitorReason.Rejected, $"Servicen afviste kaldet med HTTP {statusCode}."),
        404 => new(MonitorStatus.NotFound, MonitorReason.NotFound, "Adressen findes ikke på servicen (HTTP 404)."),
        429 => new(MonitorStatus.Degraded, MonitorReason.RateLimited, "Servicen svarede, at der er for mange kald (HTTP 429)."),
        >= 500 => new(MonitorStatus.Offline, MonitorReason.ServerError, $"Servicen svarede med en serverfejl (HTTP {statusCode})."),
        _ => new(MonitorStatus.ProtocolError, MonitorReason.UnexpectedStatus, $"Servicen svarede HTTP {statusCode}, men den forventede status er {expectedStatus}.")
    };

    /// <summary>GetAll med Master Key.</summary>
    public static MonitorEvaluation EvaluateKeyController(KeyControllerResult result, int degradedThresholdMs)
    {
        var ms = (long)result.Duration.TotalMilliseconds;
        return result.Outcome switch
        {
            KeyControllerOutcome.Success => ms > degradedThresholdMs
                ? new(MonitorStatus.Degraded, MonitorReason.Slow, $"GetAll svarede på {ms} ms, langsommere end grænsen på {degradedThresholdMs} ms.")
                : new(MonitorStatus.Online, MonitorReason.None, $"GetAll svarede på {ms} ms."),
            KeyControllerOutcome.Unauthorized or KeyControllerOutcome.Forbidden =>
                new(MonitorStatus.Unauthorized, MonitorReason.Rejected, result.Message),
            KeyControllerOutcome.NotFound => new(MonitorStatus.NotFound, MonitorReason.NotFound, result.Message),
            KeyControllerOutcome.InvalidResponse => new(MonitorStatus.ProtocolError, MonitorReason.InvalidResponse, result.Message),
            KeyControllerOutcome.BadRequest or KeyControllerOutcome.Conflict or KeyControllerOutcome.UnexpectedStatus or KeyControllerOutcome.UnknownOutcome =>
                new(MonitorStatus.ProtocolError, result.StatusCode is >= 300 and < 400 ? MonitorReason.Redirect : MonitorReason.UnexpectedStatus, result.Message),
            KeyControllerOutcome.ServerError => new(MonitorStatus.Offline, MonitorReason.ServerError, result.Message),
            KeyControllerOutcome.TooManyRequests => new(MonitorStatus.Degraded, MonitorReason.RateLimited, result.Message),
            KeyControllerOutcome.Timeout => new(MonitorStatus.Offline, MonitorReason.Timeout, result.Message),
            KeyControllerOutcome.TransportError => new(MonitorStatus.Offline, MonitorReason.ConnectionFailed, result.Message),
            KeyControllerOutcome.Blocked => new(MonitorStatus.Unknown, MonitorReason.Blocked, result.Message),
            _ => new(MonitorStatus.Unknown, MonitorReason.CheckFailed, result.Message)
        };
    }

    /// <summary>
    /// Et kald til en MCP-server (protokol eller katalog). successText er teksten ved et vellykket kald, fx antallet af tools.
    /// 401/403 er Afvist, 404 er Findes ikke (ikke Ikke konfigureret, A03), 5xx og netværksfejl er Offline, og JSON-RPC-fejl,
    /// en ukendt protokolversion, et ugyldigt svar og et for stort svar er Protokolfejl.
    /// </summary>
    public static MonitorEvaluation EvaluateMcp(McpResultDto result, int degradedThresholdMs, string successText)
    {
        var ms = (long)result.Duration.TotalMilliseconds;
        return result.Outcome switch
        {
            McpCallOutcome.Success => ms > degradedThresholdMs
                ? new(MonitorStatus.Degraded, MonitorReason.Slow, $"{successText} Svarede på {ms} ms, langsommere end grænsen på {degradedThresholdMs} ms.")
                : new(MonitorStatus.Online, MonitorReason.None, $"{successText} Svarede på {ms} ms."),
            McpCallOutcome.HttpStatus => EvaluateMcpStatusCode(result.StatusCode ?? 0),
            McpCallOutcome.Redirect => new(MonitorStatus.ProtocolError, MonitorReason.Redirect,
                $"MCP-serveren svarede med en omdirigering ({result.StatusCode}), som KeyMaster ikke følger. Brug den endelige adresse."),
            McpCallOutcome.Timeout => new(MonitorStatus.Offline, MonitorReason.Timeout, result.Message),
            McpCallOutcome.DnsFailure => new(MonitorStatus.Offline, MonitorReason.DnsFailure, result.Message),
            McpCallOutcome.ConnectionFailed => new(MonitorStatus.Offline, MonitorReason.ConnectionFailed, result.Message),
            McpCallOutcome.TlsFailure => new(MonitorStatus.Offline, MonitorReason.TlsFailure, result.Message),
            McpCallOutcome.Blocked => new(MonitorStatus.Unknown, MonitorReason.Blocked, result.Message),
            McpCallOutcome.JsonRpcError => new(MonitorStatus.ProtocolError, MonitorReason.JsonRpcError, result.Message),
            McpCallOutcome.UnsupportedProtocol => new(MonitorStatus.ProtocolError, MonitorReason.UnsupportedProtocol, result.Message),
            McpCallOutcome.InvalidResponse => new(MonitorStatus.ProtocolError, MonitorReason.InvalidResponse, result.Message),
            McpCallOutcome.TooLarge => new(MonitorStatus.ProtocolError, MonitorReason.TooLarge, result.Message),
            _ => new(MonitorStatus.Unknown, MonitorReason.CheckFailed, result.Message)
        };
    }

    private static MonitorEvaluation EvaluateMcpStatusCode(int statusCode) => statusCode switch
    {
        401 or 403 => new(MonitorStatus.Unauthorized, MonitorReason.Rejected,
            $"MCP-serveren afviste overvågningsnøglen med HTTP {statusCode}. Tjek nøglen på fanen API-nøgler."),
        404 => new(MonitorStatus.NotFound, MonitorReason.NotFound, "MCP-adressen findes ikke på servicen (HTTP 404). Tjek MCP-URL'en i registeret."),
        429 => new(MonitorStatus.Degraded, MonitorReason.RateLimited, "MCP-serveren svarede, at der er for mange kald (HTTP 429)."),
        >= 500 => new(MonitorStatus.Offline, MonitorReason.ServerError, $"MCP-serveren svarede med en serverfejl (HTTP {statusCode})."),
        _ => new(MonitorStatus.ProtocolError, MonitorReason.UnexpectedStatus, $"MCP-serveren svarede HTTP {statusCode}.")
    };

    /// <summary>
    /// Et kald af et godkendt tool. Lykkedes kaldet, er det en Protokolfejl, når tool'et svarer med isError, eller når den
    /// forventede tekst mangler. Andre fejl vurderes som andre MCP-kald.
    /// </summary>
    public static MonitorEvaluation EvaluateMcpToolTest(McpToolCallResultDto result, string toolName, int degradedThresholdMs)
    {
        if (result.Outcome != McpCallOutcome.Success)
        {
            var failed = EvaluateMcp(result, degradedThresholdMs, string.Empty);
            return failed with { Message = $"{toolName}: {failed.Message}" };
        }

        if (result.IsError)
        {
            return new(MonitorStatus.ProtocolError, MonitorReason.ToolError, $"{toolName} svarede med en fejl (isError).");
        }

        if (result.ExpectedTextFound == false)
        {
            return new(MonitorStatus.ProtocolError, MonitorReason.UnexpectedResult, $"{toolName} svarede, men svaret indeholdt ikke den forventede tekst.");
        }

        return EvaluateMcp(result, degradedThresholdMs, $"{toolName} svarede som forventet.");
    }

    /// <summary>Certifikatet. Forringet, når det udløber inden for TlsWarningDays.</summary>
    public static MonitorEvaluation EvaluateTls(TlsProbeResultDto result, DateTime now)
    {
        if (result.Outcome != HttpProbeOutcome.Responded)
        {
            return result.Outcome switch
            {
                HttpProbeOutcome.Timeout => new(MonitorStatus.Offline, MonitorReason.Timeout, result.Message),
                HttpProbeOutcome.DnsFailure => new(MonitorStatus.Offline, MonitorReason.DnsFailure, result.Message),
                HttpProbeOutcome.ConnectionFailed => new(MonitorStatus.Offline, MonitorReason.ConnectionFailed, result.Message),
                HttpProbeOutcome.TlsFailure => new(MonitorStatus.Offline, MonitorReason.TlsFailure, result.Message),
                HttpProbeOutcome.Blocked => new(MonitorStatus.Unknown, MonitorReason.Blocked, result.Message),
                _ => new(MonitorStatus.Unknown, MonitorReason.CheckFailed, result.Message)
            };
        }

        if (result.NotAfterUtc is not { } notAfter)
        {
            return new(MonitorStatus.Unknown, MonitorReason.CheckFailed, "Certifikatets udløb kunne ikke læses.");
        }

        if (notAfter <= now)
        {
            return new(MonitorStatus.Offline, MonitorReason.CertificateExpired, "Certifikatet er udløbet.");
        }

        if (result.Errors != System.Net.Security.SslPolicyErrors.None)
        {
            return new(MonitorStatus.Offline, MonitorReason.TlsFailure, $"Certifikatet er ikke gyldigt: {HttpMonitorService.DescribeErrors(result.Errors)}");
        }

        var days = (int)Math.Floor((notAfter - now).TotalDays);
        return days < MonitoringSettings.TlsWarningDays
            ? new(MonitorStatus.Degraded, MonitorReason.CertificateExpiring, $"Certifikatet udløber om {days} dage.")
            : new(MonitorStatus.Online, MonitorReason.None, $"Certifikatet er gyldigt i {days} dage endnu.");
    }

    /// <summary>
    /// Den status, siderne viser for en kontrol: servicens status, om kontrollen er slået til og konfigureret, og om den
    /// seneste måling er frisk (højst StaleFactor × intervallet gammel, plus timeout og jitter).
    /// </summary>
    public static MonitorEvaluation Display(ServiceStatus serviceStatus, MonitorCheckDto? check, MonitorTarget target, DateTime now)
    {
        switch (serviceStatus)
        {
            case ServiceStatus.Draft:
                return new(MonitorStatus.NotConfigured, MonitorReason.None, "Servicen er en kladde. Overvågningen starter, når Master Key er testet.");
            case ServiceStatus.Paused:
                return new(MonitorStatus.Paused, MonitorReason.None, "Servicen er sat på pause.");
            case ServiceStatus.Archived:
                return new(MonitorStatus.Paused, MonitorReason.None, "Servicen er arkiveret.");
        }

        if (check is null)
        {
            return new(MonitorStatus.Unknown, MonitorReason.None, "Kontrollen er ikke oprettet endnu. Den oprettes af overvågningen inden for et minut.");
        }

        if (!check.Enabled)
        {
            return new(MonitorStatus.Paused, MonitorReason.None, "Kontrollen er slået fra under Kontrolindstillinger.");
        }

        if (!target.IsConfigured)
        {
            return new(MonitorStatus.NotConfigured, MonitorReason.None, target.Missing ?? "Ikke konfigureret.");
        }

        if (check.LastRunAt is not { } lastRunAt || check.LastStatus is not { } lastStatus || lastStatus == MonitorStatus.NotConfigured)
        {
            return new(MonitorStatus.Unknown, MonitorReason.None, "Ikke målt endnu.");
        }

        if (IsStale(lastRunAt.AsUtc(), check.IntervalSeconds, check.TimeoutSeconds, now))
        {
            return new(MonitorStatus.Unknown, MonitorReason.None,
                $"Den seneste måling er ældre end {MonitoringSettings.StaleFactor} × intervallet. Tjek, at overvågningen kører.");
        }

        return new(lastStatus, check.LastReason ?? MonitorReason.None, check.LastMessage ?? lastStatus.GetDisplayDescription());
    }

    public static bool IsStale(DateTime lastRunAt, int intervalSeconds, int timeoutSeconds, DateTime now) =>
        now - lastRunAt > TimeSpan.FromSeconds((double)intervalSeconds * MonitoringSettings.StaleFactor + timeoutSeconds) + MonitoringSettings.MaxJitter;

    /// <summary>Den værste af flere statusser (fx REST health og REST-testen). Ikke konfigureret og Pauset tæller kun, når alle er det.</summary>
    public static MonitorEvaluation Worst(params MonitorEvaluation[] evaluations)
    {
        var relevant = evaluations.Where(x => x.Status is not (MonitorStatus.NotConfigured or MonitorStatus.Paused)).ToList();
        if (relevant.Count == 0)
        {
            return evaluations.FirstOrDefault(x => x.Status == MonitorStatus.Paused) ?? evaluations[0];
        }

        return relevant.OrderByDescending(x => Severity(x.Status)).First();
    }

    /// <summary>Hvor alvorlig en status er. Bruges til sortering og til den samlede status.</summary>
    public static int Severity(MonitorStatus status) => status switch
    {
        MonitorStatus.Offline => 8,
        MonitorStatus.Unauthorized => 7,
        MonitorStatus.NotFound => 6,
        MonitorStatus.ProtocolError => 5,
        MonitorStatus.Degraded => 4,
        MonitorStatus.Unknown => 3,
        MonitorStatus.Online => 2,
        MonitorStatus.Paused => 1,
        _ => 0
    };

    /// <summary>Næste kørsel: forfaldstiden + intervallet + jitter. Er den allerede passeret, regnes fra nu.</summary>
    public static DateTime NextRun(DateTime dueAt, int intervalSeconds, DateTime now, double random)
    {
        var interval = TimeSpan.FromSeconds(intervalSeconds);
        var jitter = Jitter(interval, random);
        var next = dueAt + interval + jitter;
        return next > now ? next : now + interval + jitter;
    }

    /// <summary>Første kørsel for en ny kontrol: en tilfældig andel af intervallet (højst MaxJitter ud over to minutter), så nye services ikke kører samtidig.</summary>
    public static DateTime FirstRun(DateTime now, int intervalSeconds, double random)
    {
        var spread = TimeSpan.FromSeconds(Math.Min(intervalSeconds, 120));
        return now + spread * random;
    }

    /// <summary>Jitter op til 10 % af intervallet og højst MaxJitter.</summary>
    public static TimeSpan Jitter(TimeSpan interval, double random)
    {
        var max = TimeSpan.FromTicks(Math.Min(interval.Ticks / 10, MonitoringSettings.MaxJitter.Ticks));
        return max * Math.Clamp(random, 0, 1);
    }
}
