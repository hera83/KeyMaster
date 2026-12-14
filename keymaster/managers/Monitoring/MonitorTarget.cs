namespace keymaster.Managers.Monitoring;

/// <summary>Hvad en kontrol skal kalde. Url er null, når kontrollen ikke er konfigureret, og Missing siger hvorfor.</summary>
public sealed record MonitorTarget(Uri? Url, string? Missing, bool NeedsMonitorKey = false)
{
    public bool IsConfigured => Url is not null;

    public static MonitorTarget NotConfigured(string missing) => new(null, missing);
}
