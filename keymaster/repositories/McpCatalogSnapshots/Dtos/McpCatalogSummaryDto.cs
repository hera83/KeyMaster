namespace keymaster.Repositories.McpCatalogSnapshots.Dtos;

/// <summary>Det seneste komplette katalog for en service uden indhold: antal, server og tidspunkter.</summary>
public class McpCatalogSummaryDto
{
    public Guid ServiceId { get; set; }
    public DateTime DiscoveredAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public string Hash { get; set; } = string.Empty;
    public int ToolCount { get; set; }
    public int PromptCount { get; set; }
    public int ResourceCount { get; set; }
    public string? ProtocolVersion { get; set; }
    public string? ServerName { get; set; }
    public string? ServerVersion { get; set; }
}
