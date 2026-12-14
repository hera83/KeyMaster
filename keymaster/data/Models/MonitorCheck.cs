namespace keymaster.Data.Models;

/// <summary>
/// En kontrol af én grænseflade på en service med sin egen plan og seneste resultat. Oprettes automatisk for alle services,
/// der ikke er arkiveret (én pr. slags). Kun kontroller på aktive services køres. LeaseOwner og LeaseExpiresAt sikrer, at
/// kontrollen kun køres ét sted ad gangen, også på tværs af instanser.
/// </summary>
public class MonitorCheck : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }
    public MonitorCheckKind Kind { get; set; }

    /// <summary>False: kontrollen er sat på pause og køres ikke.</summary>
    public bool Enabled { get; set; } = true;

    public int IntervalSeconds { get; set; }
    public int TimeoutSeconds { get; set; }

    /// <summary>Den forventede HTTP-status (REST-kontrollerne).</summary>
    public int? ExpectedStatus { get; set; }

    /// <summary>Svar, der tager længere tid, giver Forringet. Bruges ikke af TLS.</summary>
    public int DegradedThresholdMs { get; set; }

    /// <summary>REST-testen: den relative sti på REST-adressens vært, fx /api/Notes/GetAll. Uden sti er testen ikke konfigureret.</summary>
    public string? Path { get; set; }

    /// <summary>Næste planlagte kørsel (UTC).</summary>
    public DateTime NextRunAt { get; set; }

    public string? LeaseOwner { get; set; }
    public DateTime? LeaseExpiresAt { get; set; }

    public DateTime? LastRunAt { get; set; }
    public MonitorStatus? LastStatus { get; set; }
    public MonitorReason? LastReason { get; set; }

    /// <summary>Forklaring på seneste resultat, redigeret med SecretRedactor.</summary>
    public string? LastMessage { get; set; }

    public int? LastHttpStatus { get; set; }
    public long? LastDurationMs { get; set; }

    /// <summary>Seneste gang kontrollen gav Online eller Forringet.</summary>
    public DateTime? LastSuccessAt { get; set; }

    /// <summary>Antal målinger i træk, hvor grænsefladen var nede. Bruges af alarmerne i step 12.</summary>
    public int ConsecutiveFailures { get; set; }

    /// <summary>Antal målinger i træk, hvor grænsefladen var oppe (Online eller Forringet). Bruges til raskmelding af alarmer.</summary>
    public int ConsecutiveSuccesses { get; set; }

    /// <summary>TLS: certifikatets udløb fra seneste læsning.</summary>
    public DateTime? CertificateNotAfter { get; set; }
}
