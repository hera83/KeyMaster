namespace keymaster.Data.Models;

/// <summary>
/// En alarmregel for én hændelsestype. Reglen for "Alle services" findes altid (seedes og kan ikke slettes). Regler for et
/// miljø eller én service går forud for den: den mest specifikke regel gælder, også når den er slået fra.
/// </summary>
public class AlarmRule : EntityBase
{
    public AlarmEventType EventType { get; set; }
    public AlarmScope Scope { get; set; }

    /// <summary>Miljøet, når Scope er Environment.</summary>
    public ServiceEnvironment? Environment { get; set; }

    /// <summary>Servicen, når Scope er Service.</summary>
    public Guid? ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>"all", "env:{miljø}" eller "service:{id}". Unik sammen med EventType, så der kun er én regel pr. type og scope.</summary>
    public string ScopeKey { get; set; } = string.Empty;

    public AlarmPriority Priority { get; set; }

    /// <summary>False: typen giver ingen nye hændelser (for scopet).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Antal fejl i træk, før en hændelse åbnes (endpoints, Master Key og synkronisering).</summary>
    public int FailureThreshold { get; set; } = 3;

    /// <summary>Antal beståede målinger i træk, før et endpoint er rask igen (MCP-kataloget: antal gange, kataloget er set uændret).</summary>
    public int RecoveryThreshold { get; set; } = 2;

    /// <summary>Minutter efter den første notifikation, før en hændelse, der ikke er kvitteret, eskaleres. Null: ingen eskalering.</summary>
    public int? EscalateAfterMinutes { get; set; }

    /// <summary>TLS-certifikater: antal dage før udløb, hvor hændelsen åbnes.</summary>
    public int? ThresholdDays { get; set; }

    /// <summary>E-mailadresser adskilt af komma eller semikolon. Bruges af notifikationerne (step 14).</summary>
    public string? Recipients { get; set; }

    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}
