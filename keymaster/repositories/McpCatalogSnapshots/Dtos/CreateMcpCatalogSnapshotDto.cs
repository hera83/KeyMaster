namespace keymaster.Repositories.McpCatalogSnapshots.Dtos;

public class CreateMcpCatalogSnapshotDto
{
    public Guid ServiceId { get; set; }
    public DateTime DiscoveredAt { get; set; }
    public string Hash { get; set; } = string.Empty;
    public int ToolCount { get; set; }
    public int PromptCount { get; set; }
    public int ResourceCount { get; set; }
    public string? ProtocolVersion { get; set; }
    public string? ServerName { get; set; }
    public string? ServerVersion { get; set; }
    public string CatalogJson { get; set; } = "[]";
}
