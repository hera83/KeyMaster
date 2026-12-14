namespace keymaster.ViewModels.Monitoring;

public class McpChangeRowViewModel
{
    public DateTime DetectedAt { get; set; }
    public string KindText { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ChangeText { get; set; } = string.Empty;
    public string SeverityText { get; set; } = string.Empty;
    public string SeverityTone { get; set; } = "gray";

    /// <summary>Tools har en side med detaljer (Inspicér).</summary>
    public bool IsTool { get; set; }
}
