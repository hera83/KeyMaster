using keymaster.Data.Models;

namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>Filtre til listen over hændelser. VisibleServiceIds null betyder alle services.</summary>
public class SearchIncidentsDto
{
    public List<Guid>? VisibleServiceIds { get; set; }

    /// <summary>KeyMasters egne hændelser (uden service), fx Overvågningen kører ikke.</summary>
    public bool IncludeGlobal { get; set; } = true;

    public List<IncidentStatus>? Statuses { get; set; }
    public AlarmEventType? EventType { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public Guid? ServiceId { get; set; }
    public string? Text { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
