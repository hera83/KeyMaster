namespace keymaster.ViewModels.Shared;

/// <summary>KeyMasters overvågningsnøgle på servicen: navn, preview og status. Aldrig værdien.</summary>
public class MonitorKeyViewModel
{
    public Guid KeyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public bool IsActive { get; set; }
    public DateTime ChangedAt { get; set; }
}
