namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>En hændelse med tidslinje (ældste først) og outbox-hændelser.</summary>
public class IncidentDetailsDto
{
    public IncidentDto Incident { get; set; } = new();
    public List<IncidentEventDto> Events { get; set; } = [];
    public List<OutboxEventDto> Outbox { get; set; } = [];
}
