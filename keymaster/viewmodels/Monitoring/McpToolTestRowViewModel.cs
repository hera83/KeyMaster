namespace keymaster.ViewModels.Monitoring;

/// <summary>En godkendt tool-test (tilladelseslisten) med seneste resultat.</summary>
public class McpToolTestRowViewModel
{
    public string ToolName { get; set; } = string.Empty;
    public string ArgumentsJson { get; set; } = "{}";
    public string? ExpectedText { get; set; }
    public bool Enabled { get; set; }
    public string ApprovedBy { get; set; } = string.Empty;
    public DateTime ApprovedAt { get; set; }
    public DateTime? LastRunAt { get; set; }
    public MonitorStatusViewModel Status { get; set; } = new();
    public string LastDurationText { get; set; } = "–";
}
