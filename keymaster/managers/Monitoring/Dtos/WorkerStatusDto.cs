namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>Om overvågningens baggrundsjob kører (hjerteslaget fra denne eller en anden instans).</summary>
public sealed class WorkerStatusDto
{
    /// <summary>Workers:Enabled i denne instans.</summary>
    public bool RunsHere { get; init; }

    /// <summary>Et hjerteslag inden for MonitoringSettings.HeartbeatStaleAfter.</summary>
    public bool IsAlive { get; init; }

    public DateTime? LastBeatAt { get; init; }
    public DateTime? StartedAt { get; init; }
    public string? Instance { get; init; }
}
