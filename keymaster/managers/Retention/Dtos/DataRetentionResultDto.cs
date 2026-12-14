namespace keymaster.Managers.Retention.Dtos;

/// <summary>Antal slettede rækker pr. område i én oprydning efter opbevaringstid.</summary>
public class DataRetentionResultDto
{
    public int AuditEntries { get; set; }
    public int Mails { get; set; }
    public int SyncRuns { get; set; }
    public int Incidents { get; set; }
    public int OutboxEvents { get; set; }
    public int McpCatalogChanges { get; set; }

    public int Total => AuditEntries + Mails + SyncRuns + Incidents + OutboxEvents + McpCatalogChanges;
}
