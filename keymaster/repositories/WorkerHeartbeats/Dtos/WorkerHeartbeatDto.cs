namespace keymaster.Repositories.WorkerHeartbeats.Dtos;

/// <summary>Det seneste hjerteslag fra et baggrundsjob.</summary>
public class WorkerHeartbeatDto
{
    public string Name { get; set; } = string.Empty;
    public string Instance { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime BeatAt { get; set; }
}
