namespace keymaster.Repositories.Incidents.Dtos;

public class IncidentSearchResultDto
{
    public List<IncidentDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
