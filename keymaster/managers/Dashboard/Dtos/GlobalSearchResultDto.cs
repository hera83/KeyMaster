using keymaster.Repositories.Consumers.Dtos;
using keymaster.Repositories.Incidents.Dtos;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Resultatet af den globale søgning pr. gruppe med det samlede antal.</summary>
public class GlobalSearchResultDto
{
    public List<ServiceListItemDto> Services { get; set; } = [];
    public int ServiceTotal { get; set; }
    public List<RemoteKeyListItemDto> Keys { get; set; } = [];
    public int KeyTotal { get; set; }
    public List<ConsumerListItemDto> Consumers { get; set; } = [];
    public int ConsumerTotal { get; set; }
    public List<IncidentDto> Incidents { get; set; } = [];
    public int IncidentTotal { get; set; }

    public int Total => ServiceTotal + KeyTotal + ConsumerTotal + IncidentTotal;
}
