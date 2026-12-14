namespace keymaster.Data.Models;

/// <summary>
/// Én linje i revisionsloggen. Kan kun tilføjes (KeyMasterDbContext afviser ændring og sletning).
/// Fritekstfelterne er redigeret for secrets, før de gemmes, og indeholder aldrig IP-adresser.
/// </summary>
public class AuditEntry : EntityBase
{
    /// <summary>Tidspunktet for handlingen (UTC), fra TimeProvider.</summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>Brugerens id. Null for systemet og for login med et ukendt brugernavn.</summary>
    public Guid? ActorId { get; set; }

    /// <summary>Brugernavnet på tidspunktet, eller fx "System".</summary>
    public string ActorName { get; set; } = string.Empty;

    /// <summary>Handlingens kode fra AuditActions, fx user.created.</summary>
    public string Action { get; set; } = string.Empty;

    public string? TargetType { get; set; }
    public string? TargetId { get; set; }
    public string? TargetName { get; set; }

    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public string? Environment { get; set; }

    public string? CorrelationId { get; set; }
    public AuditResult Result { get; set; }

    /// <summary>Brugerens begrundelse (ConfirmAction).</summary>
    public string? Reason { get; set; }

    /// <summary>De ændrede felter som tekst, fx "Rolle: Læseadgang → Drift".</summary>
    public string? Changes { get; set; }
}
