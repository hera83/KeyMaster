using keymaster.Data.Models;

namespace keymaster.Repositories.SyncRuns.Dtos;

public class StartSyncRunDto
{
    public Guid ServiceId { get; set; }
    public SyncTrigger Trigger { get; set; }
    public DateTime StartedAt { get; set; }
    public string? CorrelationId { get; set; }
}
