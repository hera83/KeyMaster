namespace keymaster.Data.Models;

/// <summary>
/// En driftshændelse: én vedvarende, bekræftet fejl af én type på én service (eller i KeyMaster selv, når ServiceId er
/// null). Samtidige fejl på servicens endpoints samles i samme hændelse (IncidentEndpoint). Højst én aktiv hændelse pr.
/// DedupKey (unikt index for Status ≠ Resolved). Lukkes kun, når overvågningen bekræfter, at alle endpoints er raske.
/// </summary>
public class Incident : EntityBase
{
    /// <summary>Fortløbende nummer, der vises som I-1001.</summary>
    public int Number { get; set; }

    public Guid? ServiceId { get; set; }
    public Service? Service { get; set; }

    public AlarmEventType EventType { get; set; }
    public AlarmPriority Priority { get; set; }
    public IncidentStatus Status { get; set; } = IncidentStatus.Open;

    public string Title { get; set; } = string.Empty;

    /// <summary>Kort beskrivelse af de berørte endpoints og årsagen, redigeret med SecretRedactor.</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Fx "service:{id}:EndpointDown". Samme nøgle for alle hændelser af samme type på samme service.</summary>
    public string DedupKey { get; set; } = string.Empty;

    /// <summary>Det, hændelsen handler om, når det ikke er en tilstand (MCP-kataloget: det nye katalogs id).</summary>
    public string? SourceRef { get; set; }

    public DateTime OpenedAt { get; set; }
    public DateTime LastChangedAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTime? ResolvedAt { get; set; }

    /// <summary>True, mens et vedligeholdelsesvindue dækker hændelsen. Notifikationer undertrykkes imens.</summary>
    public bool InMaintenance { get; set; }

    /// <summary>Hvornår notifikationen "åbnet" blev lagt i outboxen. Null: ingen er sendt (fx under vedligeholdelse).</summary>
    public DateTime? NotifiedOpenedAt { get; set; }
    public DateTime? EscalatedAt { get; set; }
    public DateTime? NotifiedResolvedAt { get; set; }

    public List<IncidentEndpoint> Endpoints { get; set; } = [];
    public List<IncidentEvent> Events { get; set; } = [];
}
