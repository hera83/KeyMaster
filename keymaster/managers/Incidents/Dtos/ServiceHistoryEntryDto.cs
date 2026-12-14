namespace keymaster.Managers.Incidents.Dtos;

/// <summary>En linje i fanen Historik: en hændelse, en synkronisering eller en handling i revisionsloggen.</summary>
public class ServiceHistoryEntryDto
{
    public DateTime At { get; set; }
    public ServiceHistoryEntryKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string Actor { get; set; } = string.Empty;

    /// <summary>True, når linjen er en fejl (åben hændelse, mislykket synkronisering eller handling).</summary>
    public bool Failed { get; set; }

    /// <summary>Hændelsens id, når linjen er en hændelse (til linket).</summary>
    public Guid? IncidentId { get; set; }

    /// <summary>Revisionslinjens id, når linjen er fra revisionsloggen.</summary>
    public Guid? AuditEntryId { get; set; }
}
