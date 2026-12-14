namespace keymaster.ViewModels.Maintenance;

/// <summary>Et vedligeholdelsesvindue i listen.</summary>
public class MaintenanceWindowItemViewModel
{
    public Guid Id { get; set; }
    public string ScopeText { get; set; } = string.Empty;
    public string StateText { get; set; } = string.Empty;
    public string StateTone { get; set; } = "gray";
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? EndedEarlyAt { get; set; }
    public string? EndedEarlyBy { get; set; }

    /// <summary>Aktivt eller planlagt, så det kan afsluttes eller aflyses.</summary>
    public bool IsOpen { get; set; }

    /// <summary>Planlagt og ikke startet endnu (knappen hedder så Aflys).</summary>
    public bool IsPlanned { get; set; }

    /// <summary>Åbent, og brugeren har rollen Administrator eller Drift.</summary>
    public bool CanEnd { get; set; }
}
