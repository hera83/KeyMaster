using keymaster.Data.Models;

namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>En ny linje i tidslinjen. Teksten redigeres med SecretRedactor og afkortes af repositoriet.</summary>
public class NewIncidentEventDto
{
    public DateTime At { get; set; }
    public IncidentEventKind Kind { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? Actor { get; set; }
    public Guid? ActorId { get; set; }
}
