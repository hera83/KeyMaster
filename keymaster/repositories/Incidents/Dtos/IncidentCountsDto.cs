namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>Antal åbne og kvitterede hændelser og antal løste siden et tidspunkt.</summary>
public class IncidentCountsDto
{
    public int Open { get; set; }
    public int Acknowledged { get; set; }
    public int Resolved { get; set; }
}
