namespace keymaster.Data.Models;

/// <summary>En linje i en hændelses tidslinje: ændringer fra overvågningen, kvittering, kommentarer og notifikationer.</summary>
public class IncidentEvent : EntityBase
{
    public Guid IncidentId { get; set; }
    public Incident? Incident { get; set; }

    public DateTime At { get; set; }
    public IncidentEventKind Kind { get; set; }

    /// <summary>Teksten, redigeret med SecretRedactor.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Den bruger, der kvitterede eller kommenterede. Null for overvågningen (System).</summary>
    public string? Actor { get; set; }
    public Guid? ActorId { get; set; }
}
