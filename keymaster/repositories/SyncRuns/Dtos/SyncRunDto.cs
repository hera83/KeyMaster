using keymaster.Data.Models;

namespace keymaster.Repositories.SyncRuns.Dtos;

/// <summary>Én synkronisering af en services nøgler.</summary>
public class SyncRunDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public SyncTrigger Trigger { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public SyncRunOutcome Outcome { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string? CorrelationId { get; set; }
    public int? KeyCount { get; set; }
    public int AddedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int RemovedCount { get; set; }
    public long? DurationMs { get; set; }
}
