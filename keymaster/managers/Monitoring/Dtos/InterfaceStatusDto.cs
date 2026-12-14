using keymaster.Data.Models;

namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>De tre grænseflader og certifikatet for én service.</summary>
public sealed class InterfaceStatusDto
{
    public Guid ServiceId { get; init; }
    public MonitorEvaluation KeyController { get; init; } = Empty;

    /// <summary>Den værste af REST health og REST-testen (når den er konfigureret).</summary>
    public MonitorEvaluation Rest { get; init; } = Empty;

    /// <summary>Ikke konfigureret uden MCP-URL, ellers Ukendt, indtil MCP overvåges (step 11).</summary>
    public MonitorEvaluation Mcp { get; init; } = Empty;

    public MonitorEvaluation Tls { get; init; } = Empty;

    /// <summary>Den værste af KeyController, REST og TLS. Bruges til sortering, filter og nøgletal.</summary>
    public MonitorEvaluation Overall { get; init; } = Empty;

    public DateTime? CertificateNotAfter { get; init; }

    public static readonly MonitorEvaluation Empty = new(MonitorStatus.Unknown, MonitorReason.None, string.Empty);
}
