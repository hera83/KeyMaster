using keymaster.Data.Models;

namespace keymaster.Repositories.SyncRuns.Dtos;

/// <summary>Afslutningen af en synkronisering. ErrorMessage skal være redigeret med SecretRedactor.</summary>
public class CompleteSyncRunDto
{
    public DateTime CompletedAt { get; set; }
    public SyncRunOutcome Outcome { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public int? KeyCount { get; set; }
    public int AddedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int RemovedCount { get; set; }
    public long? DurationMs { get; set; }
}
