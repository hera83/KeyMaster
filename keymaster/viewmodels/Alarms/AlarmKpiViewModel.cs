namespace keymaster.ViewModels.Alarms;

public class AlarmKpiViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string Icon { get; set; } = "alert";
    public string? Tone { get; set; }
    /// <summary>Statusfilteret, nøgletallet linker til (open, acknowledged eller resolved).</summary>
    public string StatusFilter { get; set; } = string.Empty;
}
