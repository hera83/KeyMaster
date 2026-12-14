namespace keymaster.Repositories.MonitorChecks.Dtos;

/// <summary>Det, en bruger kan ændre på en kontrol (Kontrolindstillinger).</summary>
public class MonitorCheckSettingsDto
{
    public bool Enabled { get; set; }
    public int IntervalSeconds { get; set; }
    public int TimeoutSeconds { get; set; }
    public int? ExpectedStatus { get; set; }
    public int DegradedThresholdMs { get; set; }
    public string? Path { get; set; }
}
