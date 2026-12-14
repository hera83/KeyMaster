namespace keymaster.Data.Models;

/// <summary>Et baggrundsjobs seneste hjerteslag. Én række pr. job (Name er unikt), uanset hvilken instans der kører det.</summary>
public class WorkerHeartbeat : EntityBase
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Instansen, der skrev seneste hjerteslag (maskinnavn og proces-id). Ingen secrets.</summary>
    public string Instance { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; }
    public DateTime BeatAt { get; set; }
}
