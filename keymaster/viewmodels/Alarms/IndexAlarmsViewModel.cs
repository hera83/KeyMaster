using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Alarms;

/// <summary>Siden Alarmer: nøgletal, filtre og hændelserne.</summary>
public class IndexAlarmsViewModel
{
    public List<AlarmKpiViewModel> Kpis { get; set; } = [];
    public List<IncidentListItemViewModel> Items { get; set; } = [];
    public string? Q { get; set; }
    public List<FilterOptionViewModel> StatusOptions { get; set; } = [];
    public List<FilterOptionViewModel> EventTypeOptions { get; set; } = [];
    public List<FilterOptionViewModel> EnvironmentOptions { get; set; } = [];
    public bool HasFilter { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }

    /// <summary>Brugeren kan planlægge vedligeholdelse (Administrator eller Drift).</summary>
    public bool CanOperate { get; set; }

    /// <summary>Brugeren kan rette alarmregler (Administrator).</summary>
    public bool IsAdmin { get; set; }
}
