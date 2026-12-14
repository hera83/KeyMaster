namespace keymaster.ViewModels.Services;

/// <summary>Én synkronisering i listen på fanen KeyController.</summary>
public class SyncRunViewModel
{
    public DateTime StartedAt { get; set; }
    public string TriggerText { get; set; } = string.Empty;
    public string OutcomeText { get; set; } = string.Empty;
    public string OutcomeTone { get; set; } = "gray";
    public string? ResultText { get; set; }
    public string? ErrorText { get; set; }
    public long? DurationMs { get; set; }
    public string? CorrelationId { get; set; }
}
