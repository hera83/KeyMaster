namespace keymaster.ViewModels.Services;

/// <summary>Seneste test af forbindelsen til KeyController med de enkelte kontroller.</summary>
public class ConnectionTestViewModel
{
    public DateTime TestedAt { get; set; }
    public string OutcomeText { get; set; } = string.Empty;
    public string OutcomeTone { get; set; } = "gray";
    public string? Message { get; set; }
    public long? DurationMs { get; set; }
    public List<ConnectionCheckViewModel> Checks { get; set; } = [];
}
