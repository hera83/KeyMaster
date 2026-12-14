using keymaster.Data.Models;
using keymaster.Data.Configurations;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Monitoring;

/// <summary>Finder adressen for hver kontrol ud fra service-registeret og kontrollens sti. Rene funktioner.</summary>
public static class MonitorTargets
{
    public const string McpNotConfigured = "MCP er ikke konfigureret.";

    public const string NoToolTests = "Ingen tool-tests er godkendt. En administrator kan godkende et read-only tool på fanen MCP.";

    /// <param name="enabledToolTests">Antal godkendte tool-tests, der er slået til (kun MCP-tool-testen bruger det).</param>
    public static MonitorTarget Resolve(ServiceDto service, MonitorCheckKind kind, string? path, int enabledToolTests = 0) => kind switch
    {
        MonitorCheckKind.KeyController => Endpoint(service, ServiceEndpointKind.KeyController) is { } url
            ? new MonitorTarget(url, null)
            : MonitorTarget.NotConfigured("Servicen har ingen KeyController-URL."),
        MonitorCheckKind.RestHealth => Endpoint(service, ServiceEndpointKind.Rest) is { } url
            ? new MonitorTarget(url, null)
            : MonitorTarget.NotConfigured("Servicen har ingen REST-URL."),
        MonitorCheckKind.RestSynthetic => Synthetic(service, path),
        MonitorCheckKind.Tls => Tls(service),
        MonitorCheckKind.McpProtocol or MonitorCheckKind.McpDiscovery => Endpoint(service, ServiceEndpointKind.Mcp) is { } url
            ? new MonitorTarget(url, null, NeedsMonitorKey: true)
            : MonitorTarget.NotConfigured(McpNotConfigured),
        MonitorCheckKind.McpToolTest => Endpoint(service, ServiceEndpointKind.Mcp) is not { } url
            ? MonitorTarget.NotConfigured(McpNotConfigured)
            : enabledToolTests > 0
                ? new MonitorTarget(url, null, NeedsMonitorKey: true)
                : MonitorTarget.NotConfigured(NoToolTests),
        _ => MonitorTarget.NotConfigured("Ukendt kontrol.")
    };

    /// <summary>Kontrollerer stien til REST-testen. null, når den er gyldig (også tom: så er testen slået fra).</summary>
    public static string? ValidatePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        path = path.Trim();
        if (path.Length > MonitorCheckConfiguration.PathLength)
        {
            return $"Stien må højst være {MonitorCheckConfiguration.PathLength} tegn.";
        }

        if (!path.StartsWith('/') || path.StartsWith("//") || path.Contains('\\') || path.Any(char.IsWhiteSpace) ||
            path.Contains("://") || path.Contains('#'))
        {
            return "Stien skal starte med / og være en sti på REST-adressens vært, fx /api/Notes/GetAll. Den må ikke indeholde en anden vært, mellemrum eller #.";
        }

        return Uri.TryCreate(new Uri("https://example.invalid"), path, out var combined) && combined.Host == "example.invalid"
            ? null
            : "Stien er ikke gyldig.";
    }

    private static MonitorTarget Synthetic(ServiceDto service, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return MonitorTarget.NotConfigured("Ingen sti er valgt. Vælg en GET-sti under Kontrolindstillinger for at teste med overvågningsnøglen.");
        }

        if (Endpoint(service, ServiceEndpointKind.Rest) is not { } rest)
        {
            return MonitorTarget.NotConfigured("Servicen har ingen REST-URL.");
        }

        if (ValidatePath(path) is { } error)
        {
            return MonitorTarget.NotConfigured(error);
        }

        // Stien lægges altid på REST-adressens origin, så overvågningsnøglen aldrig sendes til en anden vært.
        var url = new Uri(new Uri(rest.GetLeftPart(UriPartial.Authority)), path.Trim());
        return url.GetLeftPart(UriPartial.Authority) == rest.GetLeftPart(UriPartial.Authority)
            ? new MonitorTarget(url, null, NeedsMonitorKey: true)
            : MonitorTarget.NotConfigured("Stien peger på en anden vært.");
    }

    private static MonitorTarget Tls(ServiceDto service)
    {
        foreach (var kind in new[] { ServiceEndpointKind.KeyController, ServiceEndpointKind.Rest, ServiceEndpointKind.Mcp })
        {
            if (Endpoint(service, kind) is { Scheme: "https" } url)
            {
                return new MonitorTarget(new Uri(url.GetLeftPart(UriPartial.Authority)), null);
            }
        }

        return MonitorTarget.NotConfigured("Servicen har ingen https-adresse, så der er intet certifikat at kontrollere.");
    }

    private static Uri? Endpoint(ServiceDto service, ServiceEndpointKind kind)
    {
        var endpoint = service.Endpoints.FirstOrDefault(x => x.Kind == kind && x.Enabled);
        return endpoint is not null && Uri.TryCreate(endpoint.Url, UriKind.Absolute, out var url) &&
               url.Scheme is "http" or "https"
            ? url
            : null;
    }
}
