using keymaster.Data.Models;

namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>En linje i hændelsens tidslinje.</summary>
public class IncidentEventDto
{
    public Guid Id { get; set; }
    public DateTime At { get; set; }
    public IncidentEventKind Kind { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? Actor { get; set; }
}
