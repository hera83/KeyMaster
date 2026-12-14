namespace keymaster.Data.Models;

/// <summary>Én synkronisering af en services nøgler. Rækken oprettes, når synkroniseringen starter, og afsluttes med udfaldet.</summary>
public class SyncRun : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }
    public SyncTrigger Trigger { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public SyncRunOutcome Outcome { get; set; } = SyncRunOutcome.Running;

    /// <summary>Navnet på KeyControllerOutcome ved fejl (fx Unauthorized eller Timeout), ellers null.</summary>
    public string? ErrorCode { get; set; }

    /// <summary>Fejlbeskeden, redigeret med SecretRedactor.</summary>
    public string? ErrorMessage { get; set; }

    public string? CorrelationId { get; set; }

    /// <summary>Antal nøgler i svaret (kun ved succes).</summary>
    public int? KeyCount { get; set; }

    public int AddedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int RemovedCount { get; set; }
    public long? DurationMs { get; set; }
}
