using keymaster.Repositories.Incidents.Dtos;

namespace keymaster.Managers.Incidents.Dtos;

/// <summary>Siden Alarmer: én side hændelser og nøgletallene for de services, brugeren har adgang til.</summary>
public class IncidentListDto
{
    public IncidentSearchResultDto Result { get; set; } = new();
    public IncidentCountsDto Counts { get; set; } = new();
}
