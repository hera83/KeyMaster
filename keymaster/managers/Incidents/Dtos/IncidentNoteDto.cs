namespace keymaster.Managers.Incidents.Dtos;

/// <summary>En kvittering eller driftskommentar fra en bruger.</summary>
public class IncidentNoteDto
{
    /// <summary>Kommentaren. Valgfri ved kvittering.</summary>
    public string? Text { get; set; }

    /// <summary>Brugernavnet på den, der kvitterer eller kommenterer.</summary>
    public string Actor { get; set; } = string.Empty;

    public Guid? ActorId { get; set; }
}
